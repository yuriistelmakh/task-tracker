namespace TaskTracker.Infrastructure.WebRtc;

public class VideoConnectionInfo
{
    public int BoardId { get; set; }
    public int UserId { get; set; }
    public bool IsCameraOn { get; set; }
    public bool IsMicrophoneOn { get; set; }
}
