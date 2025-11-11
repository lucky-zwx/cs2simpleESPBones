using cs2simpleESPBones;
using Swed64;
using System.Numerics;
using System.Runtime.InteropServices;

// 导入Windows API函数
[DllImport("user32.dll")]
static extern short GetAsyncKeyState(int vKey);

// 热键定义
int HOTKEY = 0x06; // 鼠标5键 - 用于自瞄功能
int ALT_KEY = 0xA4; // 左Alt键 - 用于切换自瞄目标

// 初始化内存读写器和渲染器
Swed swed = new Swed("cs2");
IntPtr client = swed.GetModuleBase("client.dll");

Renderer renderer = new Renderer();

// 使用主显示器实际分辨率，避免分辨率/缩放导致的偏移
if (Screen.PrimaryScreen != null)
{
    renderer.screenSize = new Vector2(Screen.PrimaryScreen.Bounds.Width, Screen.PrimaryScreen.Bounds.Height);
}
else
{
    // 设置一个默认分辨率，防止空引用异常
    renderer.screenSize = new Vector2(1920, 1080);
}

// 启动渲染线程 - 使用lambda表达式避免直接调用.Wait()
Thread renderThread = new Thread(() => renderer.Start().Wait());
renderThread.Start();

Vector2 screenSize = renderer.screenSize;

// 存储实体数据
List<Entity> entities = new List<Entity>();
Entity localPlayer = new Entity();

// 自瞄目标索引 - 用于目标切换功能
int aimTargetIndex = 0;


// 游戏内存偏移量定义 - 这些是CS2游戏中的内存地址偏移
// offsets.cs - 游戏模块偏移
int dwEntityList = 30473192;      // 实体列表地址偏移
int dwViewMatrix = 31645936;      // 视图矩阵偏移
int dwLocalPlayerPawn = 29273784; // 本地玩家Pawn偏移
int dwViewAngles = 31688304;      // 视角角度偏移

// client.dll.cs - 实体属性偏移
int m_vOldOrigin = 5536;          // 实体位置坐标
int m_iTeamNum = 1003;            // 队伍编号
int m_lifeState = 852;            // 生命状态
int m_hPlayerPawn = 2300;         // 玩家Pawn句柄
int m_vecViewOffset = 3456;       // 视角偏移
int m_modelState = 400;           // 模型状态
int m_pGameSceneNode = 816;       // 游戏场景节点
int m_iszPlayerName = 1768;       // 玩家名字
int m_iHealth = 844;              // 生命值
int m_iFOV = 648;                 // 视野范围
int m_pCameraServices = 5160;     // 相机服务
int m_bIsScoped = 10008;          // 是否开镜
int m_iIDEntIndex = 16076;        // 瞄准目标索引

// 启动功能线程
Thread triggerThread = new Thread(TriggerLoop);  // 自动扳机线程
triggerThread.Start();
Thread fovThread = new Thread(FovLoop);          // 视野修改线程
fovThread.Start();

// 辅助函数：查找最近的实体索引（避免内存分配）
int FindNearestIndex(List<Entity> list)
{
    int best = -1;
    float bestDist = float.MaxValue;
    for (int i = 0; i < list.Count; i++)
    {
        var e = list[i];
        if (e == null) continue;
        if (e.distance <= 0 || float.IsNaN(e.distance) || float.IsInfinity(e.distance)) continue;
        if (e.distance < bestDist)
        {
            bestDist = e.distance;
            best = i;
        }
    }
    return best;
}

// 主ESP循环开始

// 主循环：持续更新实体数据和执行功能
while (true)
{
    // 准备本地玩家Pawn指针，供自瞄功能使用
    IntPtr localPlayerPawn = IntPtr.Zero;

    // 在锁内构建新列表，避免与TriggerLoop线程竞争
    lock (entities)
    {
        entities.Clear();

        // 获取实体列表
        IntPtr entityList = swed.ReadPointer(client, dwEntityList);
        if (entityList == IntPtr.Zero)
        {
            continue;
        }

        // list entry
        IntPtr listEntry = swed.ReadPointer(entityList, 0x10);
        if (listEntry == IntPtr.Zero)
        {
            continue;
        }

        // 获取本地玩家数据
        localPlayerPawn = swed.ReadPointer(client, dwLocalPlayerPawn);
        if (localPlayerPawn == IntPtr.Zero)
        {
            continue;
        }

        // 缓存本地玩家队伍和位置，避免每个实体重复读取
        localPlayer.team = swed.ReadInt(localPlayerPawn, m_iTeamNum);
        localPlayer.position = swed.ReadVec(localPlayerPawn, m_vOldOrigin);
        localPlayer.view = swed.ReadVec(localPlayerPawn, m_vecViewOffset);
        // 确保origin被设置（origin = position），使自瞄计算使用正确的基础位置
        localPlayer.origin = localPlayer.position;

        // 每帧读取一次视图矩阵（避免每个实体都读取）
        float[] viewMatrix = swed.ReadMatrix(client + dwViewMatrix);

        // 遍历所有可能的实体（最多64个）
        for (int i = 0; i < 64; i++)
        {
            // 获取当前控制器
            IntPtr currentController = swed.ReadPointer(listEntry, i * 0x70);

            if (currentController == IntPtr.Zero) continue; // 检查控制器有效性

            // 获取Pawn句柄
            int pawnHandle = swed.ReadInt(currentController, m_hPlayerPawn);
            if (pawnHandle == 0) continue;

            // 获取当前Pawn，创建第二个条目
            IntPtr listEntry2 = swed.ReadPointer(entityList, 0x8 * ((pawnHandle & 0x7FFF) >> 9) + 0x10);
            if (listEntry2 == IntPtr.Zero) continue;

            // 获取当前Pawn
            IntPtr currentPawn = swed.ReadPointer(listEntry2, 0x70 * (pawnHandle & 0x1FF));
            if (currentPawn == IntPtr.Zero) continue;

            // 检查生命状态
            int lifeState = swed.ReadInt(currentPawn, m_lifeState);
            if (lifeState != 256) continue;

            int team = swed.ReadInt(currentPawn, m_iTeamNum);

            // 过滤队友（除非开启队友瞄准）
            if (team == localPlayer.team && !renderer.aimonmate)
                continue;

            // 获取场景节点和骨骼矩阵
            IntPtr sceneNode = swed.ReadPointer(currentPawn, m_pGameSceneNode);
            if (sceneNode == IntPtr.Zero) continue;

            IntPtr boneMatrix = swed.ReadPointer(sceneNode, m_modelState + 0x80); // 0x80 是 dwBoneMatrix

            // 填充实体数据
            Entity entity = new Entity(); // 创建实体对象
            entity.health = swed.ReadInt(currentPawn, m_iHealth);
            var rawName = swed.ReadString(currentController, m_iszPlayerName, 16) ?? string.Empty;
            // 避免Split分配：使用IndexOf在第一个null处截断
            int nullIdx = rawName.IndexOf('\0');
            entity.name = nullIdx >= 0 ? rawName.Substring(0, nullIdx) : rawName;
            entity.team = team; // 重用已读取的队伍值
            entity.position = swed.ReadVec(currentPawn, m_vOldOrigin);
            entity.viewOffset = swed.ReadVec(currentPawn, m_vecViewOffset);

            // 使用上面缓存的视图矩阵
            entity.position2D = Calculate.WorldToScreen(viewMatrix, entity.position, screenSize);
            entity.viewPosition2D = Calculate.WorldToScreen(viewMatrix, Vector3.Add(entity.position, entity.viewOffset), screenSize);

            entity.distance = Vector3.Distance(entity.position, localPlayer.position);
            entity.bones = Calculate.ReadBones(boneMatrix, swed);
            entity.bones2d = Calculate.ReadBones2d(entity.bones, viewMatrix, screenSize);
            entity.origin = entity.position;
            entity.view = entity.viewOffset;
            entities.Add(entity);
        }
    }

    // 更新渲染器数据
    renderer.UpdateLocalPlayer(localPlayer);
    renderer.UpdateEntities(entities.ToArray());

    // 自瞄功能：查找最近的实体而不分配排序列表
    if (entities.Count > 0 && GetAsyncKeyState(HOTKEY) < 0 && renderer.aimbot)
    {
        // 自瞄目标切换：左Alt + 鼠标5键
        if (GetAsyncKeyState(ALT_KEY) < 0)
        {
            // 添加小延迟防止快速切换
            Thread.Sleep(150);
            // 在当前列表中循环切换目标索引
            aimTargetIndex = (aimTargetIndex + 1) % Math.Max(1, entities.Count);
        }

        int targetIndex = FindNearestIndex(entities);

        // 如果aimTargetIndex有效则使用它（用户循环切换）
        if (aimTargetIndex >= 0 && aimTargetIndex < entities.Count)
            targetIndex = aimTargetIndex;

        if (targetIndex >= 0 && targetIndex < entities.Count)
        {
            // 使用每帧更新的缓存本地玩家origin/view
            Vector3 playerview = Vector3.Add(localPlayer.origin, localPlayer.view);

            // 优先瞄准头部骨骼（减少偏移），如果没有骨骼则回退到Pawn视图
            Vector3 entityview;
            var target = entities[targetIndex];
            if (target.bones != null && target.bones.Count > 2)
            {
                entityview = target.bones[2]; // 头部骨骼（世界坐标）
            }
            else
            {
                entityview = Vector3.Add(target.origin, target.view);
            }

            // 计算新的视角角度并写入游戏内存
            Vector2 newAngles = Calculate.ViewCalculate(playerview, entityview);
            Vector3 newAnglesVec3 = new Vector3(newAngles.Y, newAngles.X, 0.0f);

            swed.WriteVec(client, dwViewAngles, newAnglesVec3);
        }
    }
}

// 导入鼠标事件API
[DllImport("user32.dll", SetLastError = true)]
static extern void mouse_event(uint dwFlags, uint dx, uint dy, uint dwData, UIntPtr dwExtraInfo);

// 自动扳机循环 - 当瞄准敌人时自动射击
void TriggerLoop()
{
    while (true)
    {
        IntPtr localplayer = swed.ReadPointer(client, dwLocalPlayerPawn);
        int index = localplayer != IntPtr.Zero ? swed.ReadInt(localplayer, m_iIDEntIndex) : -1;

        if (renderer.trigger)
        {
            if (index != -1)
            {
                Thread.Sleep(80);
                // 模拟鼠标左键点击（按下 -> 短暂保持 -> 抬起）
                mouse_event(0x0002, 0, 0, 0, UIntPtr.Zero);
                Thread.Sleep(15); // 按住时间（ms），可根据需要调整
                mouse_event(0x0004, 0, 0, 0, UIntPtr.Zero);
            }
        }
    }
}

// 视野修改循环 - 修改游戏视野范围
void FovLoop()
{
    while (true)
    {
        uint desireffov = (uint)renderer.Fovdes;
        IntPtr localplayer = swed.ReadPointer(client, dwLocalPlayerPawn);
        if (localplayer == IntPtr.Zero)
        {
            continue;
        }

        IntPtr camera = swed.ReadPointer(localplayer, m_pCameraServices);
        if (camera == IntPtr.Zero)
        {
            continue;
        }

        uint currentfov = swed.ReadUInt(camera + m_iFOV);
        bool isScoped = swed.ReadBool(localplayer + m_bIsScoped);

        // 如果未开镜且当前视野不等于期望视野，则修改视野
        if (!isScoped && currentfov != desireffov)
        {
            swed.WriteUInt(camera + m_iFOV, desireffov);
        }
    }
}
