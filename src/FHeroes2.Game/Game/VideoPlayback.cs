using System.Diagnostics;
using FHeroes2.Assets;
using FHeroes2.Assets.Fonts;
using FHeroes2.Core.Audio;
using FHeroes2.Core.Diagnostics;
using FHeroes2.Core.Geometry;
using FHeroes2.Core.Imaging;
using FHeroes2.Core.Video;
using CoreAudio = FHeroes2.Core.Audio.Audio;

namespace FHeroes2.Game;

/// <summary>
/// The interface through which <c>Video::ShowVideo</c> presents frames and polls input, the
/// equivalent of the global <c>fheroes2::Display</c> and <c>LocalEvent</c> used by
/// <c>src/fheroes2/game/game_video.cpp</c>. The desktop client implements it with SDL2; unit tests
/// can supply a headless implementation.
/// </summary>
public interface IVideoHost
{
    /// <summary><c>Display::width()/height()</c> (640x480 in the reference).</summary>
    Size DisplaySize { get; }

    /// <summary>Counterpart of the palette / closure / cursor restorers of game_video.cpp:111-180.</summary>
    void BeginVideo();

    /// <summary>Sets the palette and presents <paramref name="display"/>, the <c>display.render( videoRoi )</c> call.</summary>
    void PresentFrame(Sprite display, byte[] palette, Rect dirtyRoi);

    /// <summary>
    /// Pumps the pending input events (<c>LocalEvent::HandleEvents</c>). Returns false when the
    /// application should leave the playback loop; <paramref name="skipRequested"/> is true on
    /// any key press or mouse click (<c>le.isAnyKeyPressed() || le.MouseClickLeft() ...</c>).
    /// </summary>
    bool HandleEvents(out bool skipRequested, out bool quitRequested);

    /// <summary>Suspends the thread briefly while waiting for the next frame (<c>LocalEvent::HandleEvents(delay)</c>).</summary>
    void Sleep(int milliseconds);

    /// <summary>Counterpart of the destructors of the restorers created by <c>Video::ShowVideo</c>.</summary>
    void EndVideo();

    /// <summary>
    /// Replacement of <c>Settings::GetRootDirs()</c> when the client has an explicit data
    /// directory; <see langword="null"/> uses <see cref="AssetLocator.GetRootDirectories"/>.
    /// </summary>
    IReadOnlyList<string>? GetRootDirectories() => null;
}

/// <summary>
/// A subtitle rendered over a video frame (<c>Video::Subtitle</c>, game_video.h:46-71,
/// game_video.cpp:346-379).
/// </summary>
public sealed class Subtitle
{
    private readonly Point _position;
    private readonly Sprite _subtitleImage;
    private readonly uint _startTimeMS;
    private readonly uint _endTimeMS;

    /// <summary>game_video.cpp:346-379 <c>Subtitle::Subtitle</c>.</summary>
    public Subtitle(DialogText subtitleText, uint startTimeMS, uint durationMS, Point? position = null, int maxWidth = ScreenBuffer.DefaultWidth)
    {
        ArgumentNullException.ThrowIfNull(subtitleText);
        Debug.Assert(maxWidth > 0);

        int textWidth = subtitleText.Width(maxWidth);

        // We add extra 1 to have space for contour.
        _subtitleImage = new Sprite(textWidth + 1, subtitleText.Height(textWidth) + 1);

        // Draw text and remove all shadow data if it could not be properly applied to video palette.
        // We use the black color with id = 36 so no shadow will be applied to it.
        const byte blackColor = 36;
        ImageOps.FillSprite(_subtitleImage, blackColor);

        // At the left and bottom there is space for contour left by original font shadows, we
        // leave 1 extra pixel from the right and top.
        subtitleText.Draw(0, 1, textWidth, _subtitleImage);
        ImageOps.ReplaceColorIdByTransformId(_subtitleImage, blackColor, 1);

        // Add black contour to the text.
        ImageOps.Blit(ImageOps.CreateContour(_subtitleImage, blackColor), _subtitleImage);

        // This is made to avoid overflow when calculating the end frame.
        _endTimeMS = _startTimeMS + Math.Min(durationMS, uint.MaxValue - _startTimeMS);

        Point pos = position ?? new Point(-1, -1);

        // If position has negative value: position subtitles at the bottom center by using default
        // screen size (it is currently equal to video size).
        if (pos.X < 0 || pos.Y < 0)
        {
            pos = new Point((ScreenBuffer.DefaultWidth - _subtitleImage.Width) / 2, ScreenBuffer.DefaultHeight - _subtitleImage.Height);
        }
        else
        {
            pos = new Point(pos.X - (_subtitleImage.Width / 2), pos.Y);
        }

        _position = pos;
        _startTimeMS = startTimeMS;
    }

    /// <summary><c>needRender</c> (game_video.h:55-58).</summary>
    public bool NeedRender(uint currentTimeMS) => currentTimeMS >= _startTimeMS && currentTimeMS < _endTimeMS;

    /// <summary><c>render</c> (game_video.h:60-64).</summary>
    public void Render(Sprite output, Rect frameRoi)
    {
        ImageOps.Blit(
            _subtitleImage,
            0,
            0,
            output,
            frameRoi.X + _position.X,
            frameRoi.Y + _position.Y,
            _subtitleImage.Width,
            _subtitleImage.Height);
    }

    /// <summary>The generated subtitle image, exposed for tests and inspection.</summary>
    public Sprite Image => _subtitleImage;

    /// <summary>The top-center position relative to the video frame.</summary>
    public Point Position => _position;
}

public static partial class Video
{
    /// <summary>
    /// The host used by default when <see cref="ShowVideo"/> is called without one; the desktop
    /// client sets it to its SDL2 implementation.
    /// </summary>
    public static IVideoHost? Host { get; set; }

    // Anim2 directory is used in Russian Buka version of the game (game_video.cpp:52-53).
    private static readonly string[] VideoDirectories = ["anim", "anim2", Path.Combine("heroes2", "anim"), "data"];

    /// <summary>game_video.cpp:55-62 <c>playAudio</c>.</summary>
    private static void PlayAudio(IReadOnlyList<byte[]> audioChannels)
    {
        foreach (byte[] audio in audioChannels)
        {
            if (audio.Length != 0)
            {
                Mixer.Play(audio, audio.Length, false);
            }
        }
    }

    /// <summary>game_video.cpp:64-71 <c>VideoState</c> (with the mutable frame rectangle of the reference).</summary>
    private sealed class VideoState
    {
        public VideoControl Control = VideoControl.PLAY_NONE;
        public int AreaX;
        public int AreaY;
        public int AreaWidth;
        public int AreaHeight;
        public int DelayBetweenFramesInMs;
        public int NextFrameInMs;
    }

    /// <summary><c>Video::getVideoFilePath</c> (game_video.cpp:76-102).</summary>
    public static bool GetVideoFilePath(string fileName, out string path, IReadOnlyList<string>? rootDirectories = null)
    {
        path = string.Empty;

        IReadOnlyList<string> roots = rootDirectories ?? AssetLocator.GetRootDirectories();

        foreach (string rootDir in roots)
        {
            for (int dirIdx = 0; dirIdx < VideoDirectories.Length; ++dirIdx)
            {
                string fullDirPath = AssetLocator.ConcatPath(rootDir, VideoDirectories[dirIdx]);

                if (!Directory.Exists(fullDirPath))
                {
                    continue;
                }

                if (!AssetLocator.FindFileInDir(fullDirPath, fileName, out string foundPath))
                {
                    continue;
                }

                path = foundPath;

                if (dirIdx > 0)
                {
                    // Put the current directory at the first place to increase cache hit chance.
                    (VideoDirectories[0], VideoDirectories[dirIdx]) = (VideoDirectories[dirIdx], VideoDirectories[0]);
                }

                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// <c>Video::ShowVideo</c> (game_video.cpp:104-344). The reference loop waits on
    /// <c>LocalEvent::HandleEvents</c> and <c>Game::validateCustomAnimationDelay</c>; the port
    /// performs the same frame pacing with a <see cref="Stopwatch"/> and delegates presentation
    /// and input polling to <paramref name="host"/>.
    /// </summary>
    public static bool ShowVideo(IReadOnlyList<VideoInfo> infos, IReadOnlyList<Subtitle>? subtitles = null, bool fadeColorsOnEnd = false, IVideoHost? host = null)
    {
        subtitles ??= [];
        host ??= Host;

        if (infos.Count == 0)
        {
            // What it is expected from an empty video?
            return false;
        }

        if (host is null)
        {
            return false;
        }

        // Do not allow users to close the application because of changed palette and stop any
        // cycling animation.
        host.BeginVideo();

        List<(VideoState State, SmkVideoSequence Video)> sequences = [];
        int minDelayInMs = 1000;
        Rect videoRoi = Rect.Empty;
        bool hasVideoRoi = false;

        try
        {
            foreach (VideoInfo info in infos)
            {
                if (string.IsNullOrEmpty(info.FileName))
                {
                    // What do you expect from an empty entry?
                    GameLog.Info("An empty file entry has been provided.");
                    return false;
                }

                if (info.Control == VideoControl.PLAY_NONE)
                {
                    // This entry has no action.
                    GameLog.Info($"{info.FileName} entry has no action.");
                    return false;
                }

                if (!GetVideoFilePath(info.FileName, out string videoPath, host.GetRootDirectories()))
                {
                    // File doesn't exist, so no need to even try to load it.
                    GameLog.Info($"{info.FileName} video file does not exist.");
                    return false;
                }

                SmkVideoSequence video = new(videoPath);
                if (video.FrameCount < 1)
                {
                    // The file is corrupted.
                    GameLog.Info($"{info.FileName} video file has no frames.");
                    video.Dispose();
                    return false;
                }

                int delay = (int)Math.Round(video.MicrosecondsPerFrame / 1000.0, MidpointRounding.AwayFromZero);
                minDelayInMs = Math.Min(minDelayInMs, delay);

                Rect frameRoi = new(info.Offset.X, info.Offset.Y, video.Width, video.Height);
                VideoState state = new()
                {
                    Control = info.Control,
                    AreaX = frameRoi.X,
                    AreaY = frameRoi.Y,
                    AreaWidth = frameRoi.Width,
                    AreaHeight = frameRoi.Height,
                    DelayBetweenFramesInMs = delay,
                    NextFrameInMs = delay,
                };

                if (!hasVideoRoi)
                {
                    videoRoi = frameRoi;
                    hasVideoRoi = true;
                }
                else
                {
                    videoRoi = Rect.Union(videoRoi, frameRoi);
                }

                sequences.Add((state, video));
            }

            // Center the video in the middle of the application.
            Size displaySize = host.DisplaySize;
            Point videoOffset = new((displaySize.Width - videoRoi.Width) / 2, (displaySize.Height - videoRoi.Height) / 2);
            videoRoi = new Rect(videoOffset.X + videoRoi.X, videoOffset.Y + videoRoi.Y, videoRoi.Width, videoRoi.Height);

            foreach ((VideoState state, SmkVideoSequence _) in sequences)
            {
                state.AreaX += videoOffset.X;
                state.AreaY += videoOffset.Y;
            }

            Sprite display = new(displaySize.Width, displaySize.Height);
            display.DisableTransformLayer();

            byte[] currPalette = [];
            byte[] prevPalette = [];

            // Render the first frame.
            //
            // Every video has its own palette and there is no guarantee that color number 0 would
            // correspond to a fully black pixel. To avoid this problem we read video palette first
            // and use the color closest to black to fill display.
            bool hasDisplayFilled = false;

            foreach ((VideoState state, SmkVideoSequence video) in sequences)
            {
                video.ResetFrame();

                if ((state.Control & VideoControl.PLAY_VIDEO) != 0)
                {
                    if (!hasDisplayFilled)
                    {
                        prevPalette = video.GetCurrentPalette();

                        Debug.Assert(prevPalette.Length == 256 * 3);

                        // Run through all colors to find the best matching one.
                        int bestColorValue = 255 * 255 * 3;
                        int bestColorId = 0;

                        for (int i = 0; i < 256; ++i)
                        {
                            int offset = i * 3;
                            int value = prevPalette[offset] * prevPalette[offset];
                            value += prevPalette[offset + 1] * prevPalette[offset + 1];
                            value += prevPalette[offset + 2] * prevPalette[offset + 2];

                            if (bestColorValue < value)
                            {
                                bestColorValue = value;
                                bestColorId = i;
                            }
                        }

                        ImageOps.FillSprite(display, (byte)bestColorId);
                        hasDisplayFilled = true;
                    }

                    int width = state.AreaWidth;
                    int height = state.AreaHeight;
                    video.GetNextFrame(display, state.AreaX, state.AreaY, ref width, ref height, ref prevPalette);
                    state.AreaWidth = width;
                    state.AreaHeight = height;
                }
                else
                {
                    video.SkipFrame();
                }

                state.NextFrameInMs -= minDelayInMs;
            }

            if (!hasDisplayFilled)
            {
                ImageOps.FillSprite(display, 0);
            }

            // Render subtitles on the first frame.
            foreach (Subtitle subtitle in subtitles)
            {
                if (subtitle.NeedRender(0))
                {
                    subtitle.Render(display, videoRoi);
                }
            }

            // Play audio just before rendering the frame. This is important to minimize
            // synchronization issues between audio and video.
            if (CoreAudio.IsValid())
            {
                foreach ((VideoState state, SmkVideoSequence video) in sequences)
                {
                    if ((state.Control & VideoControl.PLAY_AUDIO) != 0)
                    {
                        PlayAudio(video.AudioChannels);
                    }
                }
            }

            bool endVideo = false;
            int timePassed = 0;

            Stopwatch stopwatch = Stopwatch.StartNew();
            long nextPresentTimestamp = 0;

            while (true)
            {
                bool continueLoop = host.HandleEvents(out bool skipRequested, out bool quitRequested);
                if (!continueLoop || quitRequested)
                {
                    break;
                }

                if (skipRequested)
                {
                    Mixer.Stop();
                    break;
                }

                long now = stopwatch.ElapsedTicks;
                if (nextPresentTimestamp == 0 || now >= nextPresentTimestamp)
                {
                    // Render the prepared frame.
                    host.PresentFrame(display, prevPalette, videoRoi);

                    foreach ((VideoState state, SmkVideoSequence video) in sequences)
                    {
                        if (video.CurrentFrameId < video.FrameCount)
                        {
                            if (video.CurrentFrameId + 1 == video.FrameCount)
                            {
                                // This is the last frame in the video sequence.
                                if ((state.Control & VideoControl.PLAY_LOOP) != 0)
                                {
                                    // Since the video is in a loop, we need to restart its video and audio.
                                    video.ResetFrame();

                                    if (CoreAudio.IsValid() && (state.Control & VideoControl.PLAY_AUDIO) != 0)
                                    {
                                        PlayAudio(video.AudioChannels);
                                    }
                                }
                                else
                                {
                                    // Play last frame as long as possible.
                                    if (minDelayInMs > state.NextFrameInMs)
                                    {
                                        endVideo = true;
                                    }
                                }
                            }

                            // Prepare the next frame for render.
                            if (state.NextFrameInMs <= minDelayInMs)
                            {
                                if ((state.Control & VideoControl.PLAY_VIDEO) != 0)
                                {
                                    int width = state.AreaWidth;
                                    int height = state.AreaHeight;
                                    video.GetNextFrame(display, state.AreaX, state.AreaY, ref width, ref height, ref currPalette);
                                    state.AreaWidth = width;
                                    state.AreaHeight = height;
                                }
                                else
                                {
                                    video.SkipFrame();
                                }

                                state.NextFrameInMs = state.DelayBetweenFramesInMs;
                            }
                            else
                            {
                                if ((state.Control & VideoControl.PLAY_VIDEO) != 0)
                                {
                                    int width = state.AreaWidth;
                                    int height = state.AreaHeight;
                                    video.GetCurrentFrame(display, state.AreaX, state.AreaY, ref width, ref height, ref currPalette);
                                    state.AreaWidth = width;
                                    state.AreaHeight = height;
                                }

                                state.NextFrameInMs -= minDelayInMs;
                            }

                            if (prevPalette.Length != currPalette.Length || !prevPalette.AsSpan().SequenceEqual(currPalette))
                            {
                                // screenRestorer.changePalette( currPalette ) followed by the swap of the
                                // two palette buffers: prevPalette is the palette of the next present.
                                (currPalette, prevPalette) = (prevPalette, currPalette);
                            }
                        }
                        else if ((state.Control & VideoControl.PLAY_WAIT) == 0)
                        {
                            endVideo = true;
                        }
                    }

                    timePassed += minDelayInMs;

                    // Render subtitles on the prepared frame.
                    foreach (Subtitle subtitle in subtitles)
                    {
                        if (subtitle.NeedRender((uint)timePassed))
                        {
                            subtitle.Render(display, videoRoi);
                        }
                    }

                    if (endVideo)
                    {
                        break;
                    }

                    nextPresentTimestamp = stopwatch.ElapsedTicks + (minDelayInMs * Stopwatch.Frequency / 1000);
                }
                else
                {
                    long remainingMs = (nextPresentTimestamp - now) * 1000 / Stopwatch.Frequency;
                    host.Sleep((int)Math.Min(10, Math.Max(1, remainingMs)));
                }
            }

            if (fadeColorsOnEnd)
            {
                // Do color fade for 1 second with 15 FPS (game_video.cpp:334-337).
                ColorFade(host, display, currPalette, videoRoi);
            }
            else
            {
                ImageOps.FillSprite(display, 0);
            }

            return true;
        }
        finally
        {
            foreach ((VideoState _, SmkVideoSequence video) in sequences)
            {
                video.Dispose();
            }

            host.EndVideo();
        }
    }

    /// <summary>
    /// <c>fheroes2::colorFade</c> (ui_tool.cpp:395-491): fades the video palette to the grayscale
    /// ramp of the normalized game palette (10..36) over <paramref name="durationMs"/> at 15 FPS,
    /// presenting each grading step, and finally remaps the frame pixels through the assigned
    /// palette ids. Without a game palette the fade is skipped, matching the palette check.
    /// </summary>
    private static void ColorFade(IVideoHost host, Sprite display, byte[] palette, Rect frameRoi, uint durationMs = 1000, double fps = 15.0)
    {
        Debug.Assert(fps > 0);

        // Do a color fade only for valid palette.
        if (palette is null || palette.Length != 256 * 3)
        {
            return;
        }

        byte[]? normalizedPalette = ImageOps.GetNormalizedRgbGamePalette();
        if (normalizedPalette is null || normalizedPalette.Length < 256 * 3)
        {
            return;
        }

        byte[] assignedValue = new byte[256];

        for (int id = 0; id < 256; ++id)
        {
            int nearestDistance = int.MaxValue;

            // Yes, these values are hardcoded (ui_tool.cpp:414-416).
            const byte startGrayScaleColorId = 10;
            const byte endGrayScaleColorId = 36;

            for (byte colorId = startGrayScaleColorId; colorId <= endGrayScaleColorId; ++colorId)
            {
                int redDiff = palette[(id * 3) + 0] - normalizedPalette[(colorId * 3) + 0];
                int greenDiff = palette[(id * 3) + 1] - normalizedPalette[(colorId * 3) + 1];
                int blueDiff = palette[(id * 3) + 2] - normalizedPalette[(colorId * 3) + 2];

                int distance = (redDiff * redDiff) + (greenDiff * greenDiff) + (blueDiff * blueDiff);
                if (nearestDistance > distance)
                {
                    nearestDistance = distance;
                    assignedValue[id] = colorId;

                    if (distance == 0)
                    {
                        break;
                    }
                }
            }
        }

        byte[] endPalette = new byte[256 * 3];
        for (int i = 0; i < 256; ++i)
        {
            int src = assignedValue[i] * 3;
            endPalette[(i * 3) + 0] = normalizedPalette[src + 0];
            endPalette[(i * 3) + 1] = normalizedPalette[src + 1];
            endPalette[(i * 3) + 2] = normalizedPalette[src + 2];
        }

        uint delay = (uint)Math.Round(1000.0 / fps, MidpointRounding.AwayFromZero);

        // Gradually fade the palette.
        uint gradingSteps = durationMs / delay;
        uint gradingId = 1;
        byte[] gradingPalette = new byte[256 * 3];

        Stopwatch stopwatch = Stopwatch.StartNew();
        long nextStepTimestamp = 0;

        while (host.HandleEvents(out _, out bool quitRequested))
        {
            if (quitRequested)
            {
                break;
            }

            long now = stopwatch.ElapsedTicks;
            if (nextStepTimestamp == 0 || now >= nextStepTimestamp)
            {
                if (gradingId == gradingSteps)
                {
                    break;
                }

                for (int i = 0; i < 256 * 3; ++i)
                {
                    gradingPalette[i] = (byte)((palette[i] * (gradingSteps - gradingId) + endPalette[i] * gradingId) / gradingSteps);
                }

                host.PresentFrame(display, gradingPalette, frameRoi);
                ++gradingId;
                nextStepTimestamp = stopwatch.ElapsedTicks + ((long)delay * Stopwatch.Frequency / 1000);
            }
            else
            {
                long remainingMs = (nextStepTimestamp - now) * 1000 / Stopwatch.Frequency;
                host.Sleep((int)Math.Min(10, Math.Max(1, remainingMs)));
            }
        }

        // Convert all video frame colors to original game palette colors.
        ImageOps.ApplyPalette(
            display,
            frameRoi.X,
            frameRoi.Y,
            display,
            frameRoi.X,
            frameRoi.Y,
            frameRoi.Width,
            frameRoi.Height,
            assignedValue);
    }
}
