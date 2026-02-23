namespace TaskTracker.Domain.DTOs.VideoChat;

public class VideoParticipantDto
{
    public int UserId { get; set; }
    public bool IsCameraOn { get; set; }
    public bool IsMicrophoneOn { get; set; }
}
