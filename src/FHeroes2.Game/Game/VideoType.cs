using FHeroes2.Core.Geometry;

namespace FHeroes2.Game;

/// <summary>
/// <c>Video::VideoControl</c> (fheroes2 <c>src/fheroes2/game/game_video_type.h:30-49</c>) and
/// <c>Video::VideoInfo</c> (game_video.h:39-44). The video playback itself (<c>Video::ShowVideo</c>,
/// <c>game_video.cpp</c>) belongs to the video/audio milestones; only the data is ported so the
/// campaign scenario data can keep its playback sequences.
/// </summary>
public static partial class Video
{
    [Flags]
    public enum VideoControl : uint
    {
        PLAY_NONE = 0,
        PLAY_WAIT = 1 << 0,
        PLAY_LOOP = 1 << 1,
        PLAY_AUDIO = 1 << 2,
        PLAY_VIDEO = 1 << 3,
        PLAY_VIDEO_LOOP = PLAY_LOOP | PLAY_VIDEO,
        PLAY_CUTSCENE = PLAY_AUDIO | PLAY_VIDEO,
        PLAY_CUTSCENE_WAIT = PLAY_WAIT | PLAY_AUDIO | PLAY_VIDEO,
        PLAY_CUTSCENE_LOOP = PLAY_LOOP | PLAY_AUDIO | PLAY_VIDEO,
    }

    /// <summary><c>Video::VideoInfo</c> (game_video.h:39-44).</summary>
    public readonly record struct VideoInfo(string FileName, VideoControl Control, Point Offset = default)
    {
        public VideoInfo(string fileName, VideoControl control, int offsetX, int offsetY)
            : this(fileName, control, new Point(offsetX, offsetY))
        {
        }
    }
}
