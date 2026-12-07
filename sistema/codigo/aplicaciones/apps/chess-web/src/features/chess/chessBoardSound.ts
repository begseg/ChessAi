/**
 * Small, dependency-free board sound engine.  Legacy synthesizes these sounds
 * through Web Audio instead of loading a media file, so this stays available
 * in every board surface without a network or asset dependency.
 */
export type ChessBoardSound = 'move' | 'capture' | 'modal-accept' | 'modal-cancel'

let audioContext: AudioContext | null = null
let lastPlayedAt = 0

function getContext() {
  if (typeof window === 'undefined') return null
  const browserWindow = window as Window & { webkitAudioContext?: typeof AudioContext }
  const AudioContextClass = globalThis.AudioContext ?? browserWindow.webkitAudioContext
  if (!AudioContextClass) return null
  const context = audioContext ?? new AudioContextClass()
  audioContext = context
  if (context.state === 'suspended') void context.resume().catch(() => undefined)
  return context
}

/** Arms Web Audio during the player's gesture so the accepted async move can be heard. */
export function prepareChessBoardSound() {
  return getContext() !== null
}

function tone(context: AudioContext, frequency: number, duration: number, gain: number, offset = 0) {
  const start = context.currentTime + offset
  const oscillator = context.createOscillator()
  const volume = context.createGain()
  oscillator.type = 'sine'
  oscillator.frequency.setValueAtTime(frequency, start)
  oscillator.frequency.exponentialRampToValueAtTime(Math.max(60, frequency * 0.55), start + duration)
  volume.gain.setValueAtTime(gain, start)
  volume.gain.exponentialRampToValueAtTime(0.001, start + duration)
  oscillator.connect(volume)
  volume.connect(context.destination)
  oscillator.start(start)
  oscillator.stop(start + duration)
}

function click(context: AudioContext, gain: number, duration: number, offset = 0) {
  const start = context.currentTime + offset
  const frames = Math.max(1, Math.floor(context.sampleRate * duration))
  const buffer = context.createBuffer(1, frames, context.sampleRate)
  const data = buffer.getChannelData(0)
  for (let index = 0; index < frames; index += 1) {
    const fade = 1 - index / frames
    data[index] = (Math.random() * 2 - 1) * fade * fade
  }
  const source = context.createBufferSource()
  const filter = context.createBiquadFilter()
  const volume = context.createGain()
  filter.type = 'bandpass'
  filter.frequency.setValueAtTime(1150, start)
  filter.Q.setValueAtTime(2.8, start)
  volume.gain.setValueAtTime(gain, start)
  volume.gain.exponentialRampToValueAtTime(0.001, start + duration)
  source.buffer = buffer
  source.connect(filter)
  filter.connect(volume)
  volume.connect(context.destination)
  source.start(start)
  source.stop(start + duration)
}

/** Plays only after an accepted local action. Browser autoplay failures are intentionally non-blocking. */
export function playChessBoardSound(type: ChessBoardSound = 'move') {
  const now = Date.now()
  if (now - lastPlayedAt < 35) return false
  lastPlayedAt = now
  try {
    const context = getContext()
    if (!context) return false
    if (type === 'capture') {
      click(context, 0.45, 0.035)
      tone(context, 145, 0.09, 0.4, 0.006)
      click(context, 0.45, 0.03, 0.055)
      tone(context, 95, 0.08, 0.4, 0.058)
    } else if (type === 'modal-cancel') {
      click(context, 0.3, 0.026)
      tone(context, 220, 0.07, 0.25, 0.006)
      tone(context, 120, 0.09, 0.25, 0.062)
    } else {
      click(context, type === 'modal-accept' ? 0.42 : 0.35, 0.028)
      tone(context, type === 'modal-accept' ? 310 : 180, type === 'modal-accept' ? 0.12 : 0.055, 0.32, 0.004)
    }
    return true
  } catch {
    return false
  }
}
