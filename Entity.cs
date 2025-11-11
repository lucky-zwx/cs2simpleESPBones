using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace cs2simpleESPBones
{
    // 实体类 - 存储游戏中的玩家实体信息
    public class Entity
    {
        public IntPtr pawnAddress { get; set; }      // 棋子地址指针
        public IntPtr controllerAddress { get; set; } // 控制器地址指针
        public List<Vector3> bones { get; set; } = new List<Vector3>();  // 3D骨骼坐标列表
        public List<Vector2> bones2d { get; set; } = new List<Vector2>(); // 2D骨骼屏幕坐标列表
        public Vector3 position { get; set; }        // 世界坐标位置
        public Vector3 origin { get; set; }          // 原点位置
        public Vector3 view { get; set; }            // 视角向量
        public Vector3 viewOffset { get; set; }      // 视角偏移
        public Vector2 position2D { get; set; }      // 屏幕坐标位置
        public Vector2 viewPosition2D { get; set; }  // 屏幕坐标视角位置
        public int team { get; set; }                // 队伍编号
        public int health { get; set; }              // 生命值
        public float distance { get; set; }          // 与本地玩家的距离
        public string name { get; set; } = string.Empty; // 玩家名称
        public int index { get; set; }               // 实体索引
    }

    // 骨骼ID枚举 - 定义游戏中各个骨骼的索引
    public enum BoneIds // 它们需要按数值顺序排列，否则迭代会混乱
    {                    // 这些是从实体的视角，Handright 将是他们的右手
        Waist = 0,       // 0 - 腰部
        Neck = 5,        // 1 - 颈部
        Head = 6,        // 2 - 头部
        ShoulderLeft = 8,  // 3 - 左肩
        ForeLeft = 9,    // 4 - 左前臂
        HandLeft = 11,   // 5 - 左手
        ShoulderRight = 13, // 6 - 右肩
        ForeRight = 14,  // 7 - 右前臂
        HandRight = 16,  // 8 - 右手
        KneeLeft = 23,   // 9 - 左膝
        FeetLeft = 24,   // 10 - 左脚
        KneeRight = 26,  // 11 - 右膝
        FeetRight = 27,  // 12 - 右脚
    }
}
