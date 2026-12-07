export type ClassroomRecordingMedia = {
  stream: MediaStream;
  displayStream: MediaStream;
  microphoneStream: MediaStream;
  audioContext: AudioContext | null;
  includesDisplayAudio: boolean;
  includesMicrophoneAudio: boolean;
};

type CaptureStage = "display" | "microphone";

export type ClassroomRecordingMediaError = Error & { captureStage?: CaptureStage };

const tracks = (stream: MediaStream, kind?: "audio" | "video") => {
  if (kind === "audio") return typeof stream.getAudioTracks === "function" ? stream.getAudioTracks() : [];
  if (kind === "video") return typeof stream.getVideoTracks === "function" ? stream.getVideoTracks() : [];
  return typeof stream.getTracks === "function" ? stream.getTracks() : [];
};

const stopTracks = (streams: Array<MediaStream | null | undefined>) => {
  const stopped = new Set<MediaStreamTrack>();
  streams.forEach((stream) => tracks(stream as MediaStream).forEach((track) => {
    if (stopped.has(track)) return;
    stopped.add(track);
    track.stop();
  }));
};

const taggedError = (error: unknown, captureStage: CaptureStage): ClassroomRecordingMediaError => {
  const source = error instanceof Error ? error : new Error(String(error));
  const result = new Error(source.message) as ClassroomRecordingMediaError;
  result.name = source.name;
  result.captureStage = captureStage;
  return result;
};

export const acquireClassroomRecordingMedia = async (): Promise<ClassroomRecordingMedia> => {
  let displayStream: MediaStream;
  try {
    displayStream = await navigator.mediaDevices.getDisplayMedia({
      video: { displaySurface: "monitor" },
      audio: true,
    });
  } catch (error) {
    throw taggedError(error, "display");
  }

  let microphoneStream: MediaStream;
  try {
    microphoneStream = await navigator.mediaDevices.getUserMedia({
      video: false,
      audio: { echoCancellation: true, noiseSuppression: true },
    });
  } catch (error) {
    stopTracks([displayStream]);
    throw taggedError(error, "microphone");
  }

  const displayAudio = tracks(displayStream, "audio");
  const microphoneAudio = tracks(microphoneStream, "audio");
  const video = tracks(displayStream, "video");
  let audioContext: AudioContext | null = null;
  let mixedAudio = [...displayAudio, ...microphoneAudio];

  const AudioContextConstructor = window.AudioContext
    ?? (window as Window & { webkitAudioContext?: typeof AudioContext }).webkitAudioContext;
  if (AudioContextConstructor && mixedAudio.length > 0) {
    try {
      audioContext = new AudioContextConstructor();
      const destination = audioContext.createMediaStreamDestination();
      if (displayAudio.length > 0) audioContext.createMediaStreamSource(displayStream).connect(destination);
      if (microphoneAudio.length > 0) audioContext.createMediaStreamSource(microphoneStream).connect(destination);
      mixedAudio = destination.stream.getAudioTracks();
    } catch {
      await audioContext?.close().catch(() => undefined);
      audioContext = null;
    }
  }

  const stream = new MediaStream([...video, ...mixedAudio]);
  return {
    stream,
    displayStream,
    microphoneStream,
    audioContext,
    includesDisplayAudio: displayAudio.length > 0,
    includesMicrophoneAudio: microphoneAudio.length > 0,
  };
};

export const releaseClassroomRecordingMedia = async (media: ClassroomRecordingMedia | null) => {
  if (!media) return;
  stopTracks([media.stream, media.displayStream, media.microphoneStream]);
  await media.audioContext?.close().catch(() => undefined);
};

