using ClickableTransparentOverlay;
using ImGuiNET;
using System.Collections.Concurrent;
using System.Numerics;
using System.Runtime.InteropServices;

namespace cs2simpleESPBones
{
    public class Renderer : Overlay
    {
        // 渲染相关变量

        #region win32 API导入
        [DllImport("kernel32.dll")]
        static extern IntPtr GetConsoleWindow();

        [DllImport("user32.dll")]
        static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        const int SW_HIDE = 0; // 隐藏窗口的命令
        #endregion

        #region 设置区域

        public Vector2 screenSize = new (1920, 1080); // 屏幕分辨率，请根据您的显示器设置（例如 1920, 1080）

        // 实体快照，用于无分配迭代
        private volatile Entity[] entitySnapshot = [];

        private Entity localPlayer = new(); // 本地玩家实体
        private readonly object entityLock = new(); // 实体锁，用于线程安全

        #endregion

        #region 变量区域
        private bool enableESP = true; // 是否启用骨骼ESP
        private bool boxESP = false; // 是否启用方框ESP
        private bool snaplines = false; // 是否启用准线
        private bool fillESP = false; // 是否启用填充方框
        private bool nameESP = false; // 是否启用名字ESP
        private bool healthESP = false; // 是否启用血量ESP
        private bool fillheadESP = false; // 是否启用填充头部

        public bool trigger = false; // 自动扳机开关
        public bool aimbot = false; // 自瞄开关
        public bool aimonmate = false; // 是否瞄准队友

        public float Fovdes = 90f; // 视野范围

        private readonly float boneThickness2 = 2.0f; // 骨骼粗细
        private float snaplinePos = 0.0f; // 准线位置偏移

        private Vector4 enemyColor = new(1, 0, 0, 1); // 敌人颜色（默认红色）
        private Vector4 teamColor = new (0, 1, 0, 1); // 队友颜色（默认绿色）
        private Vector4 fillColor = new (0.3f, 0.3f, 0.3f, 0.4f); // 填充颜色（半透明白色）
        private Vector4 boneColor = new (1, 1, 1, 1); // 骨骼颜色（默认白色）
        private Vector4 nameColor = new (1, 1, 1, 1); // 名字颜色（默认白色）

        // 小型优化开关
        private bool fontReplaced = false; // 字体是否已替换
        private readonly int maxEntitiesToDraw = 90; // 每帧最大绘制实体数限制
        // 扳机半径可配置
        private float triggerRadius = 18f; // 自动扳机触发半径

        public float TriggerRadius { get => triggerRadius; set => triggerRadius = value; }
        #endregion

        void ApplyStyle()
        {
            var style = ImGui.GetStyle();
            var colors = style.Colors;

            // Genel stil ayarları
            style.WindowPadding = new Vector2(8, 8);
            style.FramePadding = new Vector2(4, 3);
            style.CellPadding = new Vector2(4, 2);
            style.ItemSpacing = new Vector2(8, 4);
            style.ItemInnerSpacing = new Vector2(4, 4);
            style.TouchExtraPadding = new Vector2(0, 0);
            style.IndentSpacing = 21.0f;
            style.ScrollbarSize = 14.0f;
            style.GrabMinSize = 12.0f;

            style.WindowBorderSize = 1.0f;
            style.ChildBorderSize = 1.0f;
            style.PopupBorderSize = 1.0f;
            style.FrameBorderSize = 0.0f;
            style.TabBorderSize = 0.0f;

            style.WindowRounding = 6.0f;
            style.ChildRounding = 6.0f;
            style.FrameRounding = 3.0f;
            style.PopupRounding = 6.0f;
            style.ScrollbarRounding = 9.0f;
            style.GrabRounding = 3.0f;
            style.TabRounding = 4.0f;

            colors[(int)ImGuiCol.Text] = new Vector4(0.90f, 0.90f, 0.90f, 1.00f);
            colors[(int)ImGuiCol.TextDisabled] = new Vector4(0.60f, 0.60f, 0.60f, 1.00f);
            colors[(int)ImGuiCol.WindowBg] = new Vector4(0.09f, 0.09f, 0.09f, 0.94f);
            colors[(int)ImGuiCol.ChildBg] = new Vector4(0.11f, 0.11f, 0.11f, 1f);
            colors[(int)ImGuiCol.PopupBg] = new Vector4(0.11f, 0.11f, 0.11f, 0.94f);
            colors[(int)ImGuiCol.Border] = new Vector4(0.27f, 0.27f, 0.27f, 0.50f);
            colors[(int)ImGuiCol.BorderShadow] = new Vector4(0.00f, 0.00f, 0.00f, 0.00f);
            colors[(int)ImGuiCol.FrameBg] = new Vector4(0.20f, 0.20f, 0.20f, 0.54f);
            colors[(int)ImGuiCol.FrameBgHovered] = new Vector4(0.27f, 0.27f, 0.27f, 0.54f);
            colors[(int)ImGuiCol.FrameBgActive] = new Vector4(0.32f, 0.32f, 0.32f, 0.54f);
            colors[(int)ImGuiCol.TitleBg] = new Vector4(0.12f, 0.12f, 0.12f, 1.00f);
            colors[(int)ImGuiCol.TitleBgActive] = new Vector4(0.12f, 0.12f, 0.12f, 1.00f);
            colors[(int)ImGuiCol.TitleBgCollapsed] = new Vector4(0.12f, 0.12f, 0.12f, 1.00f);
            colors[(int)ImGuiCol.MenuBarBg] = new Vector4(0.14f, 0.14f, 0.14f, 1.00f);
            colors[(int)ImGuiCol.ScrollbarBg] = new Vector4(0.05f, 0.05f, 0.05f, 0.54f);
            colors[(int)ImGuiCol.ScrollbarGrab] = new Vector4(0.34f, 0.34f, 0.34f, 0.54f);
            colors[(int)ImGuiCol.ScrollbarGrabHovered] = new Vector4(0.40f, 0.40f, 0.40f, 0.54f);
            colors[(int)ImGuiCol.ScrollbarGrabActive] = new Vector4(0.45f, 0.45f, 0.45f, 0.54f);
            colors[(int)ImGuiCol.CheckMark] = new Vector4(0.61f, 0.61f, 0.61f, 1.00f);
            colors[(int)ImGuiCol.SliderGrab] = new Vector4(0.61f, 0.61f, 0.61f, 1.00f);
            colors[(int)ImGuiCol.SliderGrabActive] = new Vector4(0.66f, 0.66f, 0.66f, 1.00f);
            colors[(int)ImGuiCol.Button] = new Vector4(0.20f, 0.20f, 0.20f, .34f);
            colors[(int)ImGuiCol.ButtonHovered] = new Vector4(0.27f, 0.27f, 0.27f, 0.54f);
            colors[(int)ImGuiCol.ButtonActive] = new Vector4(0.32f, 0.32f, 0.32f, 0.54f);
            colors[(int)ImGuiCol.Header] = new Vector4(0.20f, 0.20f, 0.20f, 0.54f);
            colors[(int)ImGuiCol.HeaderHovered] = new Vector4(0.27f, 0.27f, 0.27f, 0.54f);
            colors[(int)ImGuiCol.HeaderActive] = new Vector4(0.32f, 0.32f, 0.32f, 0.54f);
            colors[(int)ImGuiCol.Separator] = new Vector4(0.27f, 0.27f, 0.27f, 0.50f);
            colors[(int)ImGuiCol.SeparatorHovered] = new Vector4(0.32f, 0.32f, 0.32f, 0.54f);
            colors[(int)ImGuiCol.SeparatorActive] = new Vector4(0.37f, 0.37f, 0.37f, 0.54f);
            colors[(int)ImGuiCol.ResizeGrip] = new Vector4(0.28f, 0.28f, 0.28f, 0.29f);
            colors[(int)ImGuiCol.ResizeGripHovered] = new Vector4(0.44f, 0.44f, 0.44f, 0.29f);
            colors[(int)ImGuiCol.ResizeGripActive] = new Vector4(0.50f, 0.50f, 0.50f, 0.29f);
            colors[(int)ImGuiCol.Tab] = new Vector4(0.15f, 0.15f, 0.15f, 0.86f);
            colors[(int)ImGuiCol.TabHovered] = new Vector4(0.25f, 0.25f, 0.25f, 0.86f);
            colors[(int)ImGuiCol.TabActive] = new Vector4(0.20f, 0.20f, 0.20f, 1.00f);
            colors[(int)ImGuiCol.TabUnfocused] = new Vector4(0.10f, 0.10f, 0.10f, 0.97f);
            colors[(int)ImGuiCol.TabUnfocusedActive] = new Vector4(0.15f, 0.15f, 0.15f, 1.00f);
            colors[(int)ImGuiCol.PlotLines] = new Vector4(0.61f, 0.61f, 0.61f, 1.00f);
            colors[(int)ImGuiCol.PlotLinesHovered] = new Vector4(1.00f, 0.43f, 0.35f, 1.00f);
            colors[(int)ImGuiCol.PlotHistogram] = new Vector4(0.90f, 0.70f, 0.00f, 1.00f);
            colors[(int)ImGuiCol.PlotHistogramHovered] = new Vector4(1.00f, 0.60f, 0.00f, 1.00f);
            colors[(int)ImGuiCol.TableHeaderBg] = new Vector4(0.19f, 0.19f, 0.20f, 1.00f);
            colors[(int)ImGuiCol.TableBorderStrong] = new Vector4(0.31f, 0.31f, 0.35f, 1.00f);
            colors[(int)ImGuiCol.TableBorderLight] = new Vector4(0.23f, 0.23f, 0.25f, 1.00f);
            colors[(int)ImGuiCol.TableRowBg] = new Vector4(0.00f, 0.00f, 0.00f, 0.00f);
            colors[(int)ImGuiCol.TableRowBgAlt] = new Vector4(1.00f, 1.00f, 1.00f, 0.06f);
            colors[(int)ImGuiCol.TextSelectedBg] = new Vector4(0.26f, 0.59f, 0.98f, 0.35f);
            colors[(int)ImGuiCol.DragDropTarget] = new Vector4(1.00f, 1.00f, 0.00f, 0.90f);
            colors[(int)ImGuiCol.NavHighlight] = new Vector4(0.26f, 0.59f, 0.98f, 1.00f);
            colors[(int)ImGuiCol.NavWindowingHighlight] = new Vector4(1.00f, 1.00f, 1.00f, 0.70f);
            colors[(int)ImGuiCol.NavWindowingDimBg] = new Vector4(0.80f, 0.80f, 0.80f, 0.20f);
            colors[(int)ImGuiCol.ModalWindowDimBg] = new Vector4(0.80f, 0.80f, 0.80f, 0.35f);
        }

        ImDrawListPtr drawList;
        int activeTab = 1;

        protected override void Render()
        {
            var handle = GetConsoleWindow();
            ShowWindow(handle, SW_HIDE);

            ApplyStyle();
            Vector2 sizes = new(690, 460);
            ImGui.SetWindowSize(sizes);
            ImGui.Begin("臭抹布 CS2", ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.MenuBar | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse);

            #region font
            if (!fontReplaced)
            {
                ReplaceFont("C:\\Windows\\Fonts\\msyh.ttc", 14, FontGlyphRangeType.ChineseFull);
                fontReplaced = true;
            }
            #endregion

            if (ImGui.BeginMenuBar())
            {

                ImGui.SetCursorPosX(605);
                if (ImGui.Button("-", new Vector2(20, 20)))
                {
                    sizes = new Vector2(690, 20);
                    ImGui.SetWindowSize(sizes);
                }
                else if (ImGui.Button("+", new Vector2(20, 20)))
                {
                    sizes = new Vector2(690, 460);
                    ImGui.SetWindowSize(sizes);
                }
                else if (ImGui.Button("x", new Vector2(20, 20)))
                {
                    Environment.Exit(0);
                }


                ImGui.SetCursorPosX(315);
                ImGui.Text("臭抹布 CS2");
                ImGui.EndMenuBar();
            }

            #region sidebar
            var style = ImGui.GetStyle();
            var colors = style.Colors;

            ImGui.SetCursorPosX(ImGui.GetCursorPosX() + 5f);
            ImGui.BeginChild("LeftTabs", new Vector2(170, 0), ImGuiChildFlags.None);

            //TABS

            ImGui.SetCursorPosY(5);
            ImGui.SetCursorPosX(66.8f);
            ImGui.SetWindowFontScale(1.1f);
            ImGui.Text("臭抹布");
            ImGui.Spacing();
            ImGui.Separator();
            //ImGui.Spacing();
            ImGui.SetWindowFontScale(1.0f);

            //Rage Wallhack-Aimbot
            ImGui.SeparatorText("激进");
            ImGui.SetCursorPosX(5);
            if (ImGui.Button("透视", new Vector2(160, 35)))
            {
                activeTab = 1;
            }
            ImGui.PopStyleColor();

            ImGui.SetCursorPosX(5);
            if (ImGui.Button("自瞄", new Vector2(160, 35)))
            {
                activeTab = 2;
            }
            //Rage Wallhack-Aimbot

            // semi safe triggerbot
            ImGui.SeparatorText("半保守");
            ImGui.Spacing();
            ImGui.SetCursorPosX(5);
            if (ImGui.Button("自动扳机", new Vector2(160, 35)))
            {
                activeTab = 3;
            }
            ImGui.Spacing();
            // semi safe triggerbot

            // safe visuals fov-snaplineposx
            ImGui.SeparatorText("安全视觉");
            ImGui.Spacing();
            ImGui.SetCursorPosX(5);
            if (ImGui.Button("视野(FOV)", new Vector2(160, 35)))
            {
                activeTab = 4;
            }

            ImGui.SetCursorPosX(5);
            if (ImGui.Button("准线Y位置", new Vector2(160, 35)))
            {
                activeTab = 5;
            }
            ImGui.Spacing();
            // safe visuals fov-snaplineposx


            // other misc-exit
            ImGui.SeparatorText("其他");
            ImGui.Spacing();
            ImGui.SetCursorPosX(5);
            if (ImGui.Button("杂项", new Vector2(160, 35)))
            {
                activeTab = 6;
            }
            ImGui.PopStyleColor();

            ImGui.SetCursorPosX(5);
            if (ImGui.Button("退出", new Vector2(160, 35)))
            {
                activeTab = 7;
            }
            // other misc-exit


            ImGui.EndChild();
            ImGui.SameLine();
            #endregion

            ImGui.SameLine();

            #region tabs
            colors[(int)ImGuiCol.ChildBg] = new Vector4(0.11f, 0.11f, 0.11f, 1f);
            ImGui.SetCursorPosX(ImGui.GetCursorPosX() + 10f);
            ImGui.BeginChild("MainPanel", new Vector2(475, 00));

            switch (activeTab)
            {
                case 1:
                    WallhackTab();
                    break;

                case 2:
                    AimbotTab();
                    break;

                case 3:
                    TriggerLegit();
                    break;

                case 4:
                    VisualFovLegit();
                    break;

                case 5:
                    VisualSnaplineLegit();
                    break;

                case 6:
                    MiscTab();
                    break;

                case 7:
                    Environment.Exit(0);
                    break;
            }

            ImGui.EndChild();
            #endregion

            DrawOverlay(screenSize);
            drawList = ImGui.GetWindowDrawList();
            _ = new Vector2(screenSize.X / 2f, screenSize.Y / 2f + snaplinePos);

            // draw stuff
            if (enableESP)
            {
                var arr = entitySnapshot; // 本地副本，避免多线程访问冲突
                int drawn = 0; // 已绘制实体计数器
                for (int i = 0; i < arr.Length && drawn < maxEntitiesToDraw; i++)
                {
                    var entity = arr[i];
                    if (entity == null) continue; // 跳过空实体
                    // if (IsEntityRenderable(entity) && EntityOnScreen(entity))
                    {
                        try
                        {
                            DrawBones(entity); // 绘制实体骨骼
                        }
                        catch { } // 忽略每个实体的绘制错误，避免单个实体异常影响整个ESP渲染
                        drawn++; // 增加已绘制计数
                    }
                }
            }

            if (boxESP)
            {
                var arr = entitySnapshot; // local copy
                int drawn = 0;
                for (int i = 0; i < arr.Length && drawn < maxEntitiesToDraw; i++)
                {
                    var entity = arr[i];
                    if (entity == null) continue;
                    if (IsEntityRenderable(entity) && EntityOnScreen(entity))
                    {
                        try
                        {
                            DrawBox(entity);
                        }
                        catch { } // 忽略每个实体的绘制错误，避免单个实体异常影响整个ESP渲染
                        drawn++;
                    }
                }
            }

            if (fillheadESP)
            {
                var arr = entitySnapshot; // local copy
                int drawn = 0;
                for (int i = 0; i < arr.Length && drawn < maxEntitiesToDraw; i++)
                {
                    var entity = arr[i];
                    if (entity == null) continue;
                    if (IsEntityRenderable(entity) && EntityOnScreen(entity))
                    {
                        try
                        {
                            DrawHeadFilled(entity);
                        }
                        catch { } // ignore per-entity errors
                        drawn++;
                    }
                }
            }

            if (fillESP)
            {
                var arr = entitySnapshot; // local copy
                int drawn = 0;
                for (int i = 0; i < arr.Length && drawn < maxEntitiesToDraw; i++)
                {
                    var entity = arr[i];
                    if (entity == null) continue;
                    if (IsEntityRenderable(entity) && EntityOnScreen(entity))
                    {
                        try
                        {
                            DrawFillBox(entity);
                        }
                        catch { } // 忽略每个实体的绘制错误，避免单个实体异常影响整个ESP渲染
                        drawn++;
                    }
                }
            }

            if (healthESP)
            {
                var arr = entitySnapshot; // local copy
                int drawn = 0;
                for (int i = 0; i < arr.Length && drawn < maxEntitiesToDraw; i++)
                {
                    var entity = arr[i];
                    if (entity == null) continue;
                    if (IsEntityRenderable(entity) && EntityOnScreen(entity))
                    {
                        try
                        {
                            DrawHealth(entity);
                        }
                        catch { } // 忽略每个实体的绘制错误，避免单个实体异常影响整个ESP渲染
                        drawn++;
                    }
                }
            }

            if (nameESP)
            {
                var arr = entitySnapshot; // local copy
                int drawn = 0;
                for (int i = 0; i < arr.Length && drawn < maxEntitiesToDraw; i++)
                {
                    var entity = arr[i];
                    if (entity == null) continue;
                    if (IsEntityRenderable(entity) && EntityOnScreen(entity))
                    {
                        try
                        {
                            DrawName(entity, 0);
                        }
                        catch { } // 忽略每个实体的绘制错误，避免单个实体异常影响整个ESP渲染
                        drawn++;
                    }
                }
            }

            if (snaplines)
            {
                var arr = entitySnapshot; // local copy
                int drawn = 0;
                for (int i = 0; i < arr.Length && drawn < maxEntitiesToDraw; i++)
                {
                    var entity = arr[i];
                    if (entity == null) continue;
                    if (IsEntityRenderable(entity) && EntityOnScreen(entity))
                    {
                        try
                        {
                            DrawHeadLine(entity);
                        }
                        catch { } // 忽略每个实体的绘制错误，避免单个实体异常影响整个ESP渲染
                        drawn++;
                    }
                }
            }

            ImGui.End();

        }


        // 透视作弊选项卡 - 包含各种ESP功能设置
        private void WallhackTab()
        {
            ImGui.GetStyle().FramePadding = new Vector2(4, 4); // 设置UI元素内边距

            ImGui.Spacing(); // 添加垂直间距

            ImGui.SetCursorPosX(10);
            ImGui.Text("激进区域"); // 选项卡标题

            ImGui.SeparatorText("方框ESP设置");
            ImGui.SetCursorPosX(10);
            ImGui.Checkbox("方框ESP", ref boxESP);

            ImGui.SetCursorPosX(10);
            ImGui.Checkbox("填充方框ESP", ref fillESP);
            ImGui.Spacing();


            ImGui.SeparatorText("其他ESP设置");
            ImGui.SetCursorPosX(10);
            ImGui.Checkbox("名字ESP", ref nameESP);

            ImGui.SetCursorPosX(10);
            ImGui.Checkbox("血量ESP", ref healthESP);
            ImGui.Spacing();


            ImGui.SeparatorText("骨骼ESP设置");
            ImGui.SetCursorPosX(10);
            ImGui.Checkbox("骨骼ESP", ref enableESP);
            ImGui.SameLine();
            ImGui.Checkbox("填充头部", ref fillheadESP);

            ImGui.SeparatorText("准线");
            ImGui.SetCursorPosX(10);
            ImGui.Checkbox("准线ESP", ref snaplines);

            ImGui.SeparatorText("启用/禁用 ESP 设置");
            ImGui.Spacing();
            ImGui.SetCursorPosX(10);
            if (ImGui.Button("全部启用ESP", new Vector2(140, 35)))
            {
                enableESP = true;
                fillheadESP = true;
                boxESP = true;
                fillESP = true;
                nameESP = true;
                healthESP = true;
                snaplines = true;
                aimbot = true;
            }
            ImGui.SameLine();

            ImGui.SetCursorPosX(170);
            if (ImGui.Button("全部禁用ESP", new Vector2(140, 35)))
            {
                ImGui.SetCursorPosX(10);
                enableESP = false;
                fillheadESP = false;
                boxESP = false;
                fillESP = false;
                nameESP = false;
                healthESP = false;
                snaplines = false;
                aimbot = false;
            }
            ImGui.SameLine();

            ImGui.SetCursorPosX(330);
            if (ImGui.Button("我的偏好设置", new Vector2(140, 35)))
            {
                fillheadESP = true;
                boxESP = true;
                fillESP = true;
                nameESP = true;
                healthESP = true;
                aimbot = true;
                enemyColor = new Vector4(1, 0, 1, 1); //purple
                nameColor = new Vector4(0.6039f, 0.2627f, 1.0f, 1.0f); //light purple
                boneColor = new Vector4(1, 0, 0, 1); //red
            }
        }

        // 自瞄选项卡 - 包含自瞄相关功能设置
        private void AimbotTab()
        {
            ImGui.GetStyle().FramePadding = new Vector2(4, 4); // 设置UI元素内边距

            ImGui.Spacing(); // 添加垂直间距

            ImGui.SetCursorPosX(10);
            ImGui.Text("激进区域"); // 选项卡标题
            ImGui.Separator();

            ImGui.SetCursorPosX(10);
            ImGui.Checkbox("自瞄 - 鼠标5", ref aimbot);

            ImGui.SetCursorPosX(10);
            ImGui.Checkbox("锁定队友", ref aimonmate);
        }

        // 自动扳机选项卡 - 包含自动射击功能设置
        private void TriggerLegit()
        {
            ImGui.GetStyle().FramePadding = new Vector2(4, 4); // 设置UI元素内边距

            ImGui.Spacing(); // 添加垂直间距

            ImGui.SetCursorPosX(10);
            ImGui.Text("半保守区域"); // 选项卡标题
            ImGui.Separator();

            ImGui.SetCursorPosX(10);
            ImGui.Checkbox("自动扳机", ref trigger);
        }

        // 视野设置选项卡 - 包含FOV（视野范围）调整
        private void VisualFovLegit()
        {
            ImGui.GetStyle().FramePadding = new Vector2(4, 4); // 设置UI元素内边距

            ImGui.Spacing(); // 添加垂直间距

            ImGui.SetCursorPosX(10);
            ImGui.Text("保守区域"); // 选项卡标题
            ImGui.Separator();

            ImGui.SetCursorPosX(10);
            ImGui.SliderFloat("FOV 值", ref Fovdes, 60f, 160f);
        }

        // 准星连线设置选项卡 - 调整准星连线的垂直偏移
        private void VisualSnaplineLegit()
        {
            ImGui.GetStyle().FramePadding = new Vector2(4, 4); // 设置UI元素内边距

            ImGui.Spacing(); // 添加垂直间距

            ImGui.SetCursorPosX(10);
            ImGui.Text("保守区域"); // 选项卡标题
            ImGui.Separator(); // 添加分隔线

            ImGui.SetCursorPosX(10);
            ImGui.SliderFloat("准线 Y 偏移", ref snaplinePos, 0f, 1100f); // 准星连线垂直偏移调节滑块
        }

        private void MiscTab()
        {
            //===================TEAM COLOR=========================\\

            ImGui.Spacing();
            ImGui.Spacing();

            ImGui.SetCursorPosY(10);
            ImGui.SetCursorPosX(10);

            ImGui.Text("颜色设置");
            ImGui.Spacing();

            ImGui.Separator();

            ImGui.SetCursorPosX(10);
            ImGui.Text("队友颜色");
            ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(6, 6));
            ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 3.0f);

            ImGui.SetCursorPosX(10);
            ImGui.ColorEdit4("##teamcolor", ref teamColor,
                ImGuiColorEditFlags.NoInputs |
                ImGuiColorEditFlags.NoLabel |
                ImGuiColorEditFlags.AlphaPreviewHalf);
            ImGui.PopStyleVar(2);

            ImGui.Spacing();


            //===================ENEMY COLOR=========================\\

            ImGui.SetCursorPosX(10);
            ImGui.Text("敌人颜色");
            ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(6, 6));
            ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 3.0f);

            ImGui.SetCursorPosX(10);
            ImGui.ColorEdit4("##enemycolor", ref enemyColor,
                ImGuiColorEditFlags.NoInputs |
                ImGuiColorEditFlags.NoLabel |
                ImGuiColorEditFlags.AlphaPreviewHalf);
            ImGui.PopStyleVar(2);

            ImGui.Spacing();

            //===================BONECOLOR=========================\\
            ImGui.Separator();

            ImGui.SetCursorPosX(10);
            ImGui.Text("骨骼颜色");
            ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(6, 6));
            ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 3.0f);

            ImGui.SetCursorPosX(10);
            ImGui.ColorEdit4("##bonecolor", ref boneColor,
                ImGuiColorEditFlags.NoInputs |
                ImGuiColorEditFlags.NoLabel |
                ImGuiColorEditFlags.AlphaPreviewHalf);
            ImGui.PopStyleVar(2);

            ImGui.Spacing();

            //===================FILL COLOR=========================\\
            ImGui.Separator();

            ImGui.SetCursorPosX(10);
            ImGui.Text("填充颜色");
            ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(6, 6));
            ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 3.0f);

            ImGui.SetCursorPosX(10);
            ImGui.ColorEdit4("##fillcolor", ref fillColor,
                ImGuiColorEditFlags.NoInputs |
                ImGuiColorEditFlags.NoLabel |
                ImGuiColorEditFlags.AlphaPreviewHalf);
            ImGui.PopStyleVar(2);

            //===================NAME COLOR=========================\\
            ImGui.Separator();

            ImGui.SetCursorPosX(10);
            ImGui.Text("名字颜色");
            ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(6, 6));
            ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 3.0f);

            ImGui.SetCursorPosX(10);
            ImGui.ColorEdit4("##namecolor", ref nameColor,
                ImGuiColorEditFlags.NoInputs |
                ImGuiColorEditFlags.NoLabel |
                ImGuiColorEditFlags.AlphaPreviewHalf);
            ImGui.PopStyleVar(2);
        }


        // 检查实体是否在屏幕上
        bool EntityOnScreen(Entity entity)
        {
            if (entity.position2D.X > 0 && entity.position2D.X < screenSize.X && entity.position2D.Y > 0 && entity.position2D.Y < screenSize.Y)
            {
                return true;
            }
            return false;
        }
        
        // 绘制方法
        private void DrawBones(Entity entity)
        {
            if (!IsEntityRenderable(entity)) return; // 如果实体不可渲染则返回

            uint uintColor = ImGui.ColorConvertFloat4ToU32(boneColor); // 转换颜色格式

            float currentBoneThickness = boneThickness2 / entity.distance; // 根据距离计算当前骨骼粗细

            // 将连接的骨骼段批量绘制为路径描边以减少绘制调用
            // 骨骼链：头部、左臂、右臂、脊柱+左腿、脊柱+右腿
            // 头部线（脖子到头部）
            drawList.PathClear();
            drawList.PathLineTo(entity.bones2d[1]);
            drawList.PathLineTo(entity.bones2d[2]);
            drawList.PathStroke(uintColor, ImDrawFlags.None, currentBoneThickness);

            // 左臂链：脖子 -> 左肩 -> 左臂 -> 左手
            drawList.PathClear();
            drawList.PathLineTo(entity.bones2d[1]);
            drawList.PathLineTo(entity.bones2d[3]);
            drawList.PathLineTo(entity.bones2d[4]);
            drawList.PathLineTo(entity.bones2d[5]);
            drawList.PathStroke(uintColor, ImDrawFlags.None, currentBoneThickness);

            // 右臂链：脖子 -> 右肩 -> 右臂 -> 右手
            drawList.PathClear();
            drawList.PathLineTo(entity.bones2d[1]);
            drawList.PathLineTo(entity.bones2d[6]);
            drawList.PathLineTo(entity.bones2d[7]);
            drawList.PathLineTo(entity.bones2d[8]);
            drawList.PathStroke(uintColor, ImDrawFlags.None, currentBoneThickness);

            // 脊柱 + 左腿：脖子 -> 腰部 -> 左膝 -> 左脚
            drawList.PathClear();
            drawList.PathLineTo(entity.bones2d[1]);
            drawList.PathLineTo(entity.bones2d[0]);
            drawList.PathLineTo(entity.bones2d[9]);
            drawList.PathLineTo(entity.bones2d[10]);
            drawList.PathStroke(uintColor, ImDrawFlags.None, currentBoneThickness);

            // 脊柱 + 右腿：脖子 -> 腰部 -> 右膝 -> 右脚
            drawList.PathClear();
            drawList.PathLineTo(entity.bones2d[1]);
            drawList.PathLineTo(entity.bones2d[0]);
            drawList.PathLineTo(entity.bones2d[11]);
            drawList.PathLineTo(entity.bones2d[12]);
            drawList.PathStroke(uintColor, ImDrawFlags.None, currentBoneThickness);

            // 头部圆点
            drawList.AddCircle(entity.bones2d[2], 3 + currentBoneThickness, uintColor);
        }

        // 绘制头部填充圆点 - 在实体头部位置绘制实心圆点
        private void DrawHeadFilled(Entity entity)
        {
            uint uintColor = ImGui.ColorConvertFloat4ToU32(boneColor); // 转换颜色格式

            float currentBoneThickness = boneThickness2 / entity.distance; // 根据距离计算当前骨骼粗细

            drawList.AddCircleFilled(entity.bones2d[2], 3 + currentBoneThickness, uintColor); // 在头部位置绘制实心圆点
        }

        private void DrawBox(Entity entity)
        {
            // 计算实体高度
            float entityHeight = entity.viewPosition2D.Y - entity.position2D.Y;

            // 计算方框尺寸
            Vector2 rectTop = new(entity.viewPosition2D.X - entityHeight / 3, entity.viewPosition2D.Y); // 方框顶部位置

            Vector2 rectBottom = new(entity.position2D.X + entityHeight / 3, entity.position2D.Y); // 方框底部位置

            // 获取正确的颜色（根据队伍）
            Vector4 boxColor = localPlayer.team == entity.team ? teamColor : enemyColor;

            drawList.AddRect(rectTop, rectBottom, ImGui.ColorConvertFloat4ToU32(boxColor)); // 绘制方框

            // 根据实体距离计算边框粗细
            float borderThickness = Math.Max(1.5f, 5.0f / entity.distance); // 距离增加时边框变细

            // 边框使用黑色
            Vector4 borderColor = new(0, 0, 0, 1); // 黑色边框

            drawList.AddRect(new Vector2(rectTop.X - 2, rectTop.Y - 1),
                             new Vector2(rectBottom.X + 2, rectBottom.Y + 1),
                             ImGui.ColorConvertFloat4ToU32(borderColor), 0.0f, ImDrawFlags.None, borderThickness); // 绘制边框

        }

        // 绘制填充方框 - 在实体周围绘制实心填充的方框
        private void DrawFillBox(Entity entity)
        {
            // 计算实体高度
            float entityHeight = entity.viewPosition2D.Y - entity.position2D.Y;

            // 计算方框尺寸
            Vector2 rectTop = new (entity.viewPosition2D.X - entityHeight / 3, entity.viewPosition2D.Y); // 方框顶部位置

            Vector2 rectBottom = new(entity.position2D.X + entityHeight / 3, entity.position2D.Y); // 方框底部位置

            drawList.AddRectFilled(rectTop, rectBottom, ImGui.ColorConvertFloat4ToU32(fillColor)); // 绘制填充方框
        }

        // 绘制准星连线 - 从屏幕中心到实体头部的连线
        private void DrawHeadLine(Entity entity)
        {
            if (!IsEntityRenderable(entity)) return; // 如果实体不可渲染则返回

            // 获取正确的颜色（根据队伍）
            Vector4 lineColor = localPlayer.team == entity.team ? teamColor : enemyColor;

            // 从屏幕中心（准星）开始，加上可调节的偏移量
            Vector2 lineStart = new (screenSize.X / 2, screenSize.Y / 2 + snaplinePos); // 连线起点（屏幕中心+偏移）
            Vector2 lineEnd = new (entity.viewPosition2D.X, entity.viewPosition2D.Y); // 连线终点（实体头部）
            Vector2 headPos = entity.viewPosition2D; // 实体头部位置

            drawList.AddCircleFilled(lineEnd, 5, ImGui.ColorConvertFloat4ToU32(lineColor)); // 在头部位置绘制小圆点

            drawList.AddLine(lineStart, headPos, ImGui.ColorConvertFloat4ToU32(lineColor), 1.0f); // 绘制连线

        }

        // 绘制实体名字 - 在实体上方显示玩家名称
        private void DrawName(Entity entity, int yOffset)
        {
            if (nameESP) // 如果名字ESP功能开启
            {
                Vector2 textloc = new (entity.position2D.X - 45, entity.position2D.Y - yOffset); // 文本位置（实体上方偏移）
                drawList.AddText(textloc, ImGui.ColorConvertFloat4ToU32(nameColor), entity.name); // 绘制玩家名字
            }
        }

        // 绘制血量条 - 在实体左侧显示渐变血条
        private void DrawHealth(Entity entity)
        {
            if (entity.health <= 0 || entity.health > 100)
                return; // 跳过死亡或无效血量的实体

            float entityHeight = entity.position2D.Y - entity.viewPosition2D.Y; // 实体高度


            float leftBox = entity.viewPosition2D.X - entityHeight / 2.7f; // 血条左侧位置
            float rightBox = entity.position2D.X + entityHeight / 2.7f; // 血条右侧位置

            float barPercentage = 0.05f; // 血条宽度百分比
            float barPixelWidth = MathF.Abs(barPercentage * (leftBox - rightBox)); // 血条像素宽度

            float barHeight = entityHeight * (entity.health / 100.0f); // 根据血量计算血条高度


            Vector2 barTop = new (leftBox - barPixelWidth, entity.position2D.Y - barHeight); // 血条顶部位置
            Vector2 barBottom = new (leftBox, entity.position2D.Y); // 血条底部位置


            uint topColor = ImGui.ColorConvertFloat4ToU32(new Vector4(0, 1, 0, 1));    // 绿色（满血）
            uint bottomColor = ImGui.ColorConvertFloat4ToU32(new Vector4(1, 0, 0, 1)); // 红色（空血）

            drawList.AddRectFilledMultiColor(
                barTop,
                barBottom,
                topColor,    // 左上角颜色
                topColor,    // 右上角颜色
                bottomColor, // 右下角颜色
                bottomColor  // 左下角颜色
            ); // 绘制渐变血条

            // 根据实体距离计算边框粗细
            float borderThickness = Math.Max(1.0f, 5.0f / entity.distance); // 距离增加时边框变细

            // 边框使用黑色
            Vector4 borderColor = new (0, 0, 0, 1); // 黑色边框

            // 边框绘制：使用AddRect函数绘制边框
            drawList.AddRect(barTop - new Vector2(borderThickness, borderThickness),
                             barBottom + new Vector2(borderThickness, borderThickness),
                             ImGui.ColorConvertFloat4ToU32(borderColor), 0.0f, ImDrawFlags.None, borderThickness);
        }

        // 实体传输方法 - 基于数组的高效更新
        public void UpdateEntities(Entity[] newEntities)
        {
            // 直接使用提供的数组作为快照（调用者应传递稳定的数组或副本）
            entitySnapshot = newEntities ?? [];
        }

        // 实体传输方法 - 兼容性重载，支持IEnumerable接口
        public void UpdateEntities(System.Collections.Generic.IEnumerable<Entity> newEntities)
        {
            if (newEntities is Entity[] arr)
            {
                UpdateEntities(arr);
                return;
            }

            // 一次性转换为数组
            var list = new List<Entity>();
            foreach (var e in newEntities)
            {
                list.Add(e);
            }
            entitySnapshot = [.. list];
        }

        // 以线程安全的方式向调用者公开快照
        public Entity[] GetEntitiesSnapshot()
        {
            return entitySnapshot;
        }

        // 更新本地玩家 - 线程安全操作
        public void UpdateLocalPlayer(Entity newEntity)
        {
            lock (entityLock)
            {
                localPlayer = newEntity;
            }
        }

        // 获取本地玩家 - 线程安全操作
        public Entity GetlocalPlayer()
        {
            lock (entityLock)
            {
                return localPlayer;
            }
        }

        // 覆盖窗口绘制方法 - 创建透明覆盖层用于ESP渲染
        void DrawOverlay(Vector2 screenSize)
        {
            ImGui.SetNextWindowSize(screenSize);
            ImGui.SetNextWindowPos(new Vector2(0, 0)); // 设置窗口位置在左上角
            ImGui.Begin("00230", ImGuiWindowFlags.NoDecoration
                | ImGuiWindowFlags.NoBackground
                | ImGuiWindowFlags.NoBringToFrontOnFocus
                | ImGuiWindowFlags.NoMove
                | ImGuiWindowFlags.NoInputs
                | ImGuiWindowFlags.NoCollapse
                | ImGuiWindowFlags.NoScrollbar
                | ImGuiWindowFlags.NoScrollWithMouse
                ); // 创建无装饰、无背景的覆盖窗口
        }

        // 辅助验证方法 - 检查Vector2是否为有效值（非NaN和无穷大）
        private static bool IsFinite(Vector2 v)
        {
            return !(float.IsNaN(v.X) || float.IsInfinity(v.X) || float.IsNaN(v.Y) || float.IsInfinity(v.Y));
        }

        // 骨骼有效性检查 - 验证实体的骨骼数据是否有效
        private bool AreBonesValid(Entity entity)
        {
            if (entity.bones2d == null) return false;
            // 确保至少有13个骨骼
            if (entity.bones2d.Count < 13) return false;
            // 验证渲染器使用的各个骨骼
            for (int i = 0; i <= 12; i++)
            {
                var b = entity.bones2d[i];
                if (!IsFinite(b)) return false;
                // 合理性边界：在几个屏幕范围内
                if (Math.Abs(b.X) > screenSize.X * 4 || Math.Abs(b.Y) > screenSize.Y * 4) return false;
            }
            return true;
        }

        // 实体可渲染性检查 - 综合验证实体是否适合进行ESP渲染
        private bool IsEntityRenderable(Entity entity)
        {
            if (entity == null) return false;
            // 骨骼检查
            if (entity.bones2d == null) return false;
            if (entity.bones2d.Count < 13) return false;
            // 基本向量有效性
            if (!IsFinite(entity.position2D) || !IsFinite(entity.viewPosition2D)) return false;
            // 骨骼有效性
            if (!AreBonesValid(entity)) return false;
            // 距离有效性
            if (float.IsNaN(entity.distance) || float.IsInfinity(entity.distance) || entity.distance <= 0.01f) return false;
            // 位置在合理范围内（避免巨大的屏幕外伪影）
            if (Math.Abs(entity.position2D.X) > screenSize.X * 4 || Math.Abs(entity.position2D.Y) > screenSize.Y * 4) return false;
            if (Math.Abs(entity.viewPosition2D.X) > screenSize.X * 4 || Math.Abs(entity.viewPosition2D.Y) > screenSize.Y * 4) return false;
            // 头脚垂直距离应合理
            var headFeetDelta = Math.Abs(entity.viewPosition2D.Y - entity.position2D.Y);
            if (headFeetDelta < 2f || headFeetDelta > screenSize.Y) return false;
            return true;
        }

    }
}
