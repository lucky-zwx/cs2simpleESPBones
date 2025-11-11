using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;
using Swed64;

namespace cs2simpleESPBones
{
    public static class Calculate
    {
        // 世界坐标转屏幕坐标
        public static Vector2 WorldToScreen(float[] matrix, Vector3 pos, Vector2 windowSize)
        {
            // 尝试两种矩阵布局（原实现为一种常见约定；alt 为列/行主互换）
            // 如果某个布局产生的屏幕坐标在窗口范围内并且 clipW > 0，则采用该布局。

            // 布局 A（原实现）
            float clipWA = (matrix[12] * pos.X) + (matrix[13] * pos.Y) + (matrix[14] * pos.Z) + matrix[15];
            if (clipWA > 0.001f)
            {
                float screenXA = (matrix[0] * pos.X) + (matrix[1] * pos.Y) + (matrix[2] * pos.Z) + matrix[3];
                float screenYA = (matrix[4] * pos.X) + (matrix[5] * pos.Y) + (matrix[6] * pos.Z) + matrix[7];

                float XA = (windowSize.X / 2) + (windowSize.X / 2) * (screenXA / clipWA);
                float YA = (windowSize.Y / 2) - (windowSize.Y / 2) * (screenYA / clipWA);

                if (XA >= 0 && XA <= windowSize.X && YA >= 0 && YA <= windowSize.Y)
                    return new Vector2(XA, YA);
            }

            // 布局 B（替代：列主或其他引擎习惯）
            float clipWB = (matrix[3] * pos.X) + (matrix[7] * pos.Y) + (matrix[11] * pos.Z) + matrix[15];
            if (clipWB > 0.001f)
            {
                float screenXB = (matrix[0] * pos.X) + (matrix[4] * pos.Y) + (matrix[8] * pos.Z) + matrix[12];
                float screenYB = (matrix[1] * pos.X) + (matrix[5] * pos.Y) + (matrix[9] * pos.Z) + matrix[13];

                float XB = (windowSize.X / 2) + (windowSize.X / 2) * (screenXB / clipWB);
                float YB = (windowSize.Y / 2) - (windowSize.Y / 2) * (screenYB / clipWB);

                if (XB >= 0 && XB <= windowSize.X && YB >= 0 && YB <= windowSize.Y)
                    return new Vector2(XB, YB);
            }

            // 若两种布局都没返回（例如在视野外或都未落于窗体范围），仍然返回原始布局的投影（若 clip>0）或默认无效值
            if (clipWA > 0.001f)
            {
                float screenXA = (matrix[0] * pos.X) + (matrix[1] * pos.Y) + (matrix[2] * pos.Z) + matrix[3];
                float screenYA = (matrix[4] * pos.X) + (matrix[5] * pos.Y) + (matrix[6] * pos.Z) + matrix[7];
                float XA = (windowSize.X / 2) + (windowSize.X / 2) * (screenXA / clipWA);
                float YA = (windowSize.Y / 2) - (windowSize.Y / 2) * (screenYA / clipWA);
                return new Vector2(XA, YA);
            }

            return new Vector2(-99, -99);
        }

        // 读取骨骼数据
        public static List<Vector3> ReadBones(IntPtr boneAddress, Swed swed)
        {
            byte[] boneBytes = swed.ReadBytes(boneAddress, 27 * 32 + 16); // 获取最大值，27 = 骨骼ID数量，32为步长
            List<Vector3> bones = new List<Vector3>();
            // 遍历所有骨骼ID并读取坐标
            foreach (var boneId in Enum.GetValues(typeof(BoneIds)))
            {
                float x = BitConverter.ToSingle(boneBytes, (int)boneId * 32 + 0);
                float y = BitConverter.ToSingle(boneBytes, (int)boneId * 32 + 4);
                float z = BitConverter.ToSingle(boneBytes, (int)boneId * 32 + 8);
                Vector3 currentBone = new Vector3(x, y, z);
                bones.Add(currentBone);
            }
            return bones;
        }
        
        // 将3D骨骼坐标转换为2D屏幕坐标
        public static List<Vector2> ReadBones2d(List<Vector3> bones, float[] viewMatrix, Vector2 screenSize)
        {
            List<Vector2> bones2d = new List<Vector2>();
            // 遍历所有3D骨骼并转换为2D坐标
            foreach (Vector3 bone in bones)
            {
                Vector2 bone2d = WorldToScreen(viewMatrix,bone, screenSize);
                bones2d.Add(bone2d);
            }
            return bones2d;
        }

        // 计算自瞄角度
        public static Vector2 ViewCalculate(Vector3 from, Vector3 to)
        {
            float yaw;
            float pitch;

            // 计算坐标差
            float deltaX = to.X - from.X;
            float deltaY = to.Y - from.Y;
            // 计算偏航角（水平角度）
            yaw = (float)(Math.Atan2(deltaY, deltaX) * 180 / Math.PI);

            // 计算俯仰角（垂直角度）
            float deltaZ = to.Z - from.Z;
            double distance = Math.Sqrt(Math.Pow(deltaX, 2) + Math.Pow(deltaY, 2));
            pitch = -(float)(Math.Atan2(deltaZ, distance) * 180 / (float)Math.PI);

            return new Vector2(yaw, pitch);

        }
    }
}
