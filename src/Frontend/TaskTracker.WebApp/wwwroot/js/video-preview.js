let previewStream = null;

export async function startPreview(videoElementId) {
    try {
        const videoElement = document.getElementById(videoElementId);
        if (!videoElement) {
            console.error("Video element not found:", videoElementId);
            await new Promise(resolve => setTimeout(resolve, 100));
            return startPreview(videoElementId);
        }

        previewStream = await navigator.mediaDevices.getUserMedia({ 
            video: true, 
            audio: true 
        });

        videoElement.srcObject = previewStream;
        await videoElement.play();
    } catch (error) {
        console.error("Error starting preview:", error);
    }
}

export function toggleVideoPreview() {
    if (previewStream) {
        const videoTrack = previewStream.getVideoTracks()[0];
        if (videoTrack) {
            videoTrack.enabled = !videoTrack.enabled;
            return videoTrack.enabled;
        }
    }
    return false;
}

export function toggleAudioPreview() {
    if (previewStream) {
        const audioTrack = previewStream.getAudioTracks()[0];
        if (audioTrack) {
            audioTrack.enabled = !audioTrack.enabled;
            return audioTrack.enabled;
        }
    }
    return false;
}

export function stopPreview() {
    if (previewStream) {
        previewStream.getTracks().forEach(track => track.stop());
        previewStream = null;
    }
}
