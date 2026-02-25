let localStream;
let peerConnections = {};
let remoteStreams = {};
let screenStream = null;
let signalRConnection;
let currentAudioDeviceId = null;
let currentVideoDeviceId = null;

const config = {
    iceServers: [
        { urls: "stun:stun.l.google.com:19302" }
    ]
};

async function startConnection(boardId, userId, isMicrophoneOn, isCameraOn, hubUrl, dotNetHelper) {
    window.currentBoardId = boardId;
    window.currentUserId = userId;
    window.dotNetHelper = dotNetHelper;

    signalRConnection = new signalR.HubConnectionBuilder()
        .withUrl(hubUrl)
        .build();

    signalRConnection.onclose((error) => {
        console.error('[SignalR] Connection closed:', error);
    });

    function createFakeStream() {
        const canvas = document.createElement('canvas');
        canvas.width = 640;
        canvas.height = 480;
        const ctx = canvas.getContext('2d');

        const colors = ['#FF6B6B', '#4ECDC4', '#45B7D1', '#FFA07A', '#98D8C8'];
        ctx.fillStyle = colors[userId % colors.length];
        ctx.fillRect(0, 0, canvas.width, canvas.height);
        ctx.fillStyle = 'white';
        ctx.font = '48px Arial';
        ctx.fillText(`User ${userId}`, 200, 240);

        const videoStream = canvas.captureStream(30);

        const audioContext = new AudioContext();
        const oscillator = audioContext.createOscillator();
        const destination = audioContext.createMediaStreamDestination();
        oscillator.connect(destination);
        oscillator.start();

        const fakeStream = new MediaStream([
            ...videoStream.getVideoTracks(),
            ...destination.stream.getAudioTracks()
        ]);

        return fakeStream;
    }

    signalRConnection.on("ReceiveSignal", async (signalData) => {
        const fromUserId = signalData.fromUserId || signalData.FromUserId;
        const type = signalData.type || signalData.Type;
        const payload = signalData.payload || signalData.Payload;

        if (!payload) {
            return;
        }

        let data;
        try {
            data = JSON.parse(payload);
        } catch (e) {
            return;
        }

        if (type === "offer") {
            await handleOffer(fromUserId, data);
        } else if (type === "answer") {
            await handleAnswer(fromUserId, data);
        } else if (type === "candidate" && data) {
            await handleCandidate(fromUserId, data);
        }
    });

    signalRConnection.on("ExistingParticipants", async (participants) => {
        for (const participant of participants) {
            const userId = participant.userId || participant.UserId;

            if (!userId) {
                continue;
            }

            createPeerConnection(userId);

            if (dotNetHelper) {
                dotNetHelper.invokeMethodAsync('OnExistingParticipantsLoaded', userId);
            }
        }
    });

    signalRConnection.on("UserJoined", async (userData) => {
        const userId = userData.userId || userData.UserId;

        if (!userId) {
            return;
        }

        createPeerConnection(userId);

        if (dotNetHelper) {
            dotNetHelper.invokeMethodAsync('OnUserJoined', userId);
        }
    });

    signalRConnection.on("UserLeft", (userId) => {
        closePeerConnection(userId);

        if (dotNetHelper) {
            dotNetHelper.invokeMethodAsync('OnUserLeft', userId);
        }
    });

        await signalRConnection.start();

        try {
            const constraints = {
                video: currentVideoDeviceId ? { deviceId: { exact: currentVideoDeviceId } } : true,
                audio: currentAudioDeviceId ? { deviceId: { exact: currentAudioDeviceId } } : true
            };

            localStream = await navigator.mediaDevices.getUserMedia(constraints);

            if (!currentVideoDeviceId || !currentAudioDeviceId) {
                const videoTrack = localStream.getVideoTracks()[0];
                const audioTrack = localStream.getAudioTracks()[0];
                if (videoTrack) currentVideoDeviceId = videoTrack.getSettings().deviceId;
                if (audioTrack) currentAudioDeviceId = audioTrack.getSettings().deviceId;
            }

            attachLocalStream();
        } catch (err) {
            localStream = createFakeStream();
            attachLocalStream();
        }

        await signalRConnection.invoke("JoinChat", boardId, userId, isMicrophoneOn, isCameraOn)
            .catch(err => console.error(`Failed to join chat:`, err));
    }

    function attachLocalStream() {
        if (!localStream) return;

        const localVideo = document.getElementById("localVideo");
        if (localVideo) {
            localVideo.srcObject = localStream;
        }

        const localVideoPinned = document.getElementById("localVideo-pinned");
        if (localVideoPinned) {
            localVideoPinned.srcObject = localStream;
        }
    }

function createPeerConnection(userId) {
    if (peerConnections[userId]) {
        return peerConnections[userId];
    }

    const pc = new RTCPeerConnection(config);

    const isPolite = window.currentUserId < userId;
    pc.isPolite = isPolite;
    pc.makingOffer = false;
    pc.ignoreOffer = false;
    pc.candidateQueue = [];

    if (localStream) {
        localStream.getTracks().forEach(track => {
            pc.addTrack(track, localStream);
        });
    }

    pc.ontrack = (event) => {
        const stream = event.streams[0];

        remoteStreams[userId] = stream;

        if (window.dotNetHelper) {
            window.dotNetHelper.invokeMethodAsync('CreateRemoteVideoElement', userId);
        }

        const attachStreamToVideo = () => {
            const videoElement = document.getElementById(`remoteVideo-${userId}`);
            const videoPinnedElement = document.getElementById(`remoteVideo-${userId}-pinned`);
            const videoThumbnailElement = document.getElementById(`remoteVideo-${userId}-thumbnail`);

            let attached = false;

            if (videoElement) {
                if (videoElement.srcObject !== stream) {
                    videoElement.srcObject = stream;
                }
                attached = true;
            }

            if (videoPinnedElement) {
                if (videoPinnedElement.srcObject !== stream) {
                    videoPinnedElement.srcObject = stream;
                }
                attached = true;
            }

            if (videoThumbnailElement) {
                if (videoThumbnailElement.srcObject !== stream) {
                    videoThumbnailElement.srcObject = stream;
                }
                attached = true;
            }

            if (!attached) {
                setTimeout(attachStreamToVideo, 50);
            }
        };

        attachStreamToVideo();
    };

    pc.onicecandidate = (event) => {
        if (event.candidate) {
            const candidateJson = JSON.stringify(event.candidate);
            signalRConnection.invoke("SendSignal", window.currentBoardId, userId, "candidate", candidateJson)
                .catch(err => console.error(err));
        }
    };

    pc.onnegotiationneeded = async () => {
        try {
            pc.makingOffer = true;
            await pc.setLocalDescription();
            const offerJson = JSON.stringify(pc.localDescription);
            await signalRConnection.invoke("SendSignal", window.currentBoardId, userId, "offer", offerJson);
        } catch (err) {
            console.error(err);
        } finally {
            pc.makingOffer = false;
        }
    };

    pc.oniceconnectionstatechange = () => {
        if (pc.iceConnectionState === 'failed' || pc.iceConnectionState === 'disconnected') {
            console.warn(`Connection issue with userId: ${userId}`);
        }
    };

    peerConnections[userId] = pc;
    return pc;
}

async function processCandidateQueue(pc) {
    while (pc.candidateQueue && pc.candidateQueue.length > 0) {
        const candidate = pc.candidateQueue.shift();
        try {
            await pc.addIceCandidate(candidate);
        } catch (err) {
            console.error("Error adding queued candidate:", err);
        }
    }
}

async function handleOffer(fromUserId, offer) {
    const pc = createPeerConnection(fromUserId);

    const offerCollision = (pc.signalingState !== "stable" || pc.makingOffer);
    const ignoreOffer = !pc.isPolite && offerCollision;

    if (ignoreOffer) {
        return;
    }

    try {
        await pc.setRemoteDescription(new RTCSessionDescription(offer));
        await processCandidateQueue(pc);

        const answer = await pc.createAnswer();
        await pc.setLocalDescription(answer);

        const answerJson = JSON.stringify(answer);
        await signalRConnection.invoke("SendSignal", window.currentBoardId, fromUserId, "answer", answerJson);
    } catch (err) {
        console.error(err);
    }
}

async function handleAnswer(fromUserId, answer) {
    const pc = peerConnections[fromUserId];
    if (pc) {
        try {
            await pc.setRemoteDescription(new RTCSessionDescription(answer));
            await processCandidateQueue(pc);
        } catch (err) {
            console.error(err);
        }
    }
}

async function handleCandidate(fromUserId, candidate) {
    const pc = peerConnections[fromUserId];
    if (pc) {
        try {
            const rtcCandidate = new RTCIceCandidate(candidate);
            if (!pc.remoteDescription) {
                pc.candidateQueue.push(rtcCandidate);
            } else {
                await pc.addIceCandidate(rtcCandidate);
            }
        } catch (err) {
            console.error("Error with ICE candidate:", err);
        }
    }
}

function closePeerConnection(userId) {
    if (peerConnections[userId]) {
        peerConnections[userId].close();
        delete peerConnections[userId];
    }

    if (remoteStreams[userId]) {
        delete remoteStreams[userId];
    }

    const videoElement = document.getElementById(`remoteVideo-${userId}`);
    if (videoElement) {
        videoElement.srcObject = null;
    }

    const videoPinnedElement = document.getElementById(`remoteVideo-${userId}-pinned`);
    if (videoPinnedElement) {
        videoPinnedElement.srcObject = null;
    }

    const videoThumbnailElement = document.getElementById(`remoteVideo-${userId}-thumbnail`);
    if (videoThumbnailElement) {
        videoThumbnailElement.srcObject = null;
    }
}

async function toggleVideo() {
    if (localStream) {
        const videoTrack = localStream.getVideoTracks()[0];
        if (videoTrack) {
            videoTrack.enabled = !videoTrack.enabled;
            return videoTrack.enabled;
        }
    }
    return false;
}

async function toggleAudio() {
    if (localStream) {
        const audioTrack = localStream.getAudioTracks()[0];
        if (audioTrack) {
            audioTrack.enabled = !audioTrack.enabled;
            return audioTrack.enabled;
        }
    }
    return false;
}

async function toggleScreenShare() {
    if (screenStream) {
        screenStream.getTracks().forEach(track => track.stop());
        screenStream = null;

        const screenShareVideo = document.getElementById("screenShareVideo");
        if (screenShareVideo) {
            screenShareVideo.srcObject = null;
        }

        const screenShareVideoPinned = document.getElementById("screenShareVideo-pinned");
        if (screenShareVideoPinned) {
            screenShareVideoPinned.srcObject = null;
        }

        if (localStream) {
            const cameraTrack = localStream.getVideoTracks()[0];
            if (cameraTrack) {
                Object.values(peerConnections).forEach(pc => {
                    const senders = pc.getSenders();
                    const videoSender = senders.find(s => s.track && s.track.kind === 'video');

                    if (videoSender) {
                        videoSender.replaceTrack(cameraTrack);
                    } else {
                        pc.addTrack(cameraTrack, localStream);
                    }
                });
            }
        }

        return false;
    }

    try {
        screenStream = await navigator.mediaDevices.getDisplayMedia({
            video: {
                cursor: "always"
            },
            audio: false
        });

        screenStream.getVideoTracks()[0].onended = async () => {
            screenStream = null;

            const screenShareVideo = document.getElementById("screenShareVideo");
            if (screenShareVideo) {
                screenShareVideo.srcObject = null;
            }

            const screenShareVideoPinned = document.getElementById("screenShareVideo-pinned");
            if (screenShareVideoPinned) {
                screenShareVideoPinned.srcObject = null;
            }

            if (localStream) {
                const cameraTrack = localStream.getVideoTracks()[0];
                if (cameraTrack) {
                    Object.values(peerConnections).forEach(pc => {
                        const senders = pc.getSenders();
                        const videoSender = senders.find(s => s.track && s.track.kind === 'video');

                        if (videoSender) {
                            videoSender.replaceTrack(cameraTrack);
                        } else {
                            pc.addTrack(cameraTrack, localStream);
                        }
                    });
                }
            }

            if (window.dotNetHelper) {
                window.dotNetHelper.invokeMethodAsync('OnScreenShareStopped');
            }
        };

        attachScreenStream();

        Object.values(peerConnections).forEach(pc => {
            const screenTrack = screenStream.getVideoTracks()[0];
            const senders = pc.getSenders();
            const videoSender = senders.find(s => s.track && s.track.kind === 'video');

            if (videoSender) {
                videoSender.replaceTrack(screenTrack);
            } else {
                pc.addTrack(screenTrack, screenStream);
            }
        });

        return true;
    } catch (err) {
        console.error("Failed to start screen share:", err);
        return false;
    }
}

function attachScreenStream() {
    if (!screenStream) return;

    const screenShareVideo = document.getElementById("screenShareVideo");
    if (screenShareVideo) {
        screenShareVideo.srcObject = screenStream;
    }

    const screenShareVideoPinned = document.getElementById("screenShareVideo-pinned");
    if (screenShareVideoPinned) {
        screenShareVideoPinned.srcObject = screenStream;
    }
}

async function leaveCall(userId) {
    if (localStream) {
        localStream.getTracks().forEach(track => track.stop());
        localStream = null;
    }

    if (screenStream) {
        screenStream.getTracks().forEach(track => track.stop());
        screenStream = null;
    }

    Object.keys(peerConnections).forEach(peerId => {
        peerConnections[peerId].close();
    });
    peerConnections = {};

    if (signalRConnection) {
        await signalRConnection.invoke("LeaveChat", window.currentBoardId, userId);
        await signalRConnection.stop();
        signalRConnection = null;
    }
}

window.webRtcInterop = {
    init: (boardId, userId, isMicrophoneOn, isCameraOn, hubUrl, dotNetHelper) => {
        return startConnection(parseInt(boardId), userId, isMicrophoneOn, isCameraOn, hubUrl, dotNetHelper);
    },
    toggleVideo: () => toggleVideo(),
    toggleAudio: () => toggleAudio(),
    toggleScreenShare: () => toggleScreenShare(),
    leaveCall: (userId) => leaveCall(userId),
    getAvailableDevices: async () => {
        try {
            const devices = await navigator.mediaDevices.enumerateDevices();
            return devices.map(device => ({
                deviceId: device.deviceId,
                kind: device.kind,
                label: device.label || `${device.kind} ${device.deviceId.substring(0, 8)}`
            }));
        } catch (err) {
            console.error("Failed to enumerate devices:", err);
            return [];
        }
    },
    getCurrentDevices: () => {
        return {
            audioDeviceId: currentAudioDeviceId,
            videoDeviceId: currentVideoDeviceId
        };
    },
    changeAudioDevice: async (deviceId) => {
        if (!localStream) return;

        try {
            const newStream = await navigator.mediaDevices.getUserMedia({
                audio: { deviceId: { exact: deviceId } },
                video: false
            });

            const newAudioTrack = newStream.getAudioTracks()[0];
            const oldAudioTrack = localStream.getAudioTracks()[0];

            localStream.removeTrack(oldAudioTrack);
            localStream.addTrack(newAudioTrack);
            oldAudioTrack.stop();

            Object.values(peerConnections).forEach(pc => {
                const sender = pc.getSenders().find(s => s.track && s.track.kind === 'audio');
                if (sender) {
                    sender.replaceTrack(newAudioTrack);
                }
            });

            currentAudioDeviceId = deviceId;
        } catch (err) {
            console.error("Failed to change audio device:", err);
            throw err;
        }
    },
    changeVideoDevice: async (deviceId) => {
        if (!localStream) return;

        try {
            const newStream = await navigator.mediaDevices.getUserMedia({
                video: { deviceId: { exact: deviceId } },
                audio: false
            });

            const newVideoTrack = newStream.getVideoTracks()[0];
            const oldVideoTrack = localStream.getVideoTracks()[0];

            localStream.removeTrack(oldVideoTrack);
            localStream.addTrack(newVideoTrack);
            oldVideoTrack.stop();

            Object.values(peerConnections).forEach(pc => {
                const sender = pc.getSenders().find(s => s.track && s.track.kind === 'video' && !s.track.label.includes('screen'));
                if (sender) {
                    sender.replaceTrack(newVideoTrack);
                }
            });

            currentVideoDeviceId = deviceId;
            attachLocalStream();
        } catch (err) {
            console.error("Failed to change video device:", err);
            throw err;
        }
    }
};

const observer = new MutationObserver(() => {
    attachLocalStream();
    attachScreenStream();

    Object.keys(remoteStreams).forEach(userId => {
        const stream = remoteStreams[userId];
        if (stream) {
            const videoElement = document.getElementById(`remoteVideo-${userId}`);
            const videoPinnedElement = document.getElementById(`remoteVideo-${userId}-pinned`);
            const videoThumbnailElement = document.getElementById(`remoteVideo-${userId}-thumbnail`);

            if (videoElement && (!videoElement.srcObject || videoElement.srcObject.id !== stream.id)) {
                videoElement.srcObject = stream;
            }
            if (videoPinnedElement && (!videoPinnedElement.srcObject || videoPinnedElement.srcObject.id !== stream.id)) {
                videoPinnedElement.srcObject = stream;
            }
            if (videoThumbnailElement && (!videoThumbnailElement.srcObject || videoThumbnailElement.srcObject.id !== stream.id)) {
                videoThumbnailElement.srcObject = stream;
            }
        }
    });
});

if (document.body) {
    observer.observe(document.body, { 
        childList: true, 
        subtree: true 
    });
}