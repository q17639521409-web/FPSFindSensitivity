using System;
using System.Collections.Generic;

namespace FPSFind.Pure
{
    /// <summary>准星外观设置（可 JsonUtility 序列化，字段名即 JSON 键名）。</summary>
    [Serializable]
    public class CrosshairSettings
    {
        /// <summary>样式：cross / dot / circle。</summary>
        public string style = "cross";
        /// <summary>HTML RGBA 颜色。</summary>
        public string color = "#00FF00FF";
        /// <summary>准星臂长（像素）。</summary>
        public int size = 4;
        /// <summary>中心间隙（像素）。</summary>
        public int gap = 2;
        /// <summary>是否描边。</summary>
        public bool outline = true;
        /// <summary>是否显示中心点。</summary>
        public bool centerDot = false;
    }

    /// <summary>靶子外观设置。</summary>
    [Serializable]
    public class TargetSettings
    {
        /// <summary>HTML RGBA 颜色。</summary>
        public string color = "#FF4444FF";
    }

    /// <summary>画面性能设置（默认不限帧、关垂直同步）。</summary>
    [Serializable]
    public class VideoSettings
    {
        /// <summary>帧率上限；0 表示不限。</summary>
        public int fpsCap = 0;
        /// <summary>垂直同步开关，默认关。</summary>
        public bool vSync = false;
        /// <summary>分辨率，如 "1920x1080"。</summary>
        public string resolution = "1920x1080";
    }

    /// <summary>应用设置根对象（settings.json）。</summary>
    [Serializable]
    public class AppSettings
    {
        /// <summary>鼠标 DPI。</summary>
        public int dpi = 800;
        /// <summary>游戏档案标识，如 cs2 / valorant。</summary>
        public string gameProfile = "cs2";
        /// <summary>游戏内灵敏度。</summary>
        public float sensitivity = 1.0f;
        /// <summary>水平 FOV（度），语义见 ARCHITECTURE §3.5。</summary>
        public float fov = 106f;
        /// <summary>准星设置。</summary>
        public CrosshairSettings crosshair = new CrosshairSettings();
        /// <summary>靶子设置。</summary>
        public TargetSettings target = new TargetSettings();
        /// <summary>画面设置。</summary>
        public VideoSettings video = new VideoSettings();
    }

    /// <summary>用户档案（profile.json）。</summary>
    [Serializable]
    public class UserProfile
    {
        /// <summary>鼠标垫宽度（厘米）。</summary>
        public float mousepadWidthCm = 45f;
        /// <summary>主玩游戏标识。</summary>
        public string mainGame = "cs2";
        /// <summary>当前灵敏度对应的 cm/360；CS2 锚点 800 DPI × 1.0 → 51.95。</summary>
        public double currentCmPer360 = 51.95;
        /// <summary>更新时间（ISO 8601，由调用方写入）。</summary>
        public string updatedAt = "";
    }

    /// <summary>单局历史记录（history.json 的元素）。</summary>
    [Serializable]
    public class SessionRecord
    {
        /// <summary>记录唯一标识。</summary>
        public string id = "";
        /// <summary>记录时间（ISO 8601，由调用方写入）。</summary>
        public string date = "";
        /// <summary>模式：training / quick / normal。</summary>
        public string mode = "training";
        /// <summary>轮次名称（训练局用）。</summary>
        public string roundName = "";
        /// <summary>本局结算数据（复用既有 struct）。</summary>
        public SessionResult result;
        /// <summary>PSA 结果区间中心 cm/360；训练局填 0。</summary>
        public double centerCmPer360;
        /// <summary>PSA 结果区间下限 cm/360；训练局填 0。</summary>
        public double lowCmPer360;
        /// <summary>PSA 结果区间上限 cm/360；训练局填 0。</summary>
        public double highCmPer360;
        /// <summary>用户最终选定 cm/360；未选填 0。</summary>
        public double chosenCmPer360;
        /// <summary>本局实际使用的 cm/360（训练局=当前设置换算值；查找局=基线）；0=未知。</summary>
        public double playedCmPer360;
    }

    /// <summary>历史数据根对象（history.json）。</summary>
    [Serializable]
    public class HistoryData
    {
        /// <summary>会话记录列表，头部最旧、尾部最新。</summary>
        public List<SessionRecord> sessions = new List<SessionRecord>();
    }

    /// <summary>历史追加与裁剪（纯逻辑，可单测）。</summary>
    public static class HistoryOps
    {
        /// <summary>追加记录；超过 maxSessions 时移除最旧（列表头部）。maxSessions&lt;1 抛 ArgumentOutOfRangeException；data/record 为 null 抛 ArgumentNullException。</summary>
        public static void Append(HistoryData data, SessionRecord record, int maxSessions = 200)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            if (record == null) throw new ArgumentNullException(nameof(record));
            if (maxSessions < 1) throw new ArgumentOutOfRangeException(nameof(maxSessions), "maxSessions 必须 >= 1");
            if (data.sessions == null) data.sessions = new List<SessionRecord>();

            data.sessions.Add(record);
            while (data.sessions.Count > maxSessions)
            {
                data.sessions.RemoveAt(0);
            }
        }
    }
}