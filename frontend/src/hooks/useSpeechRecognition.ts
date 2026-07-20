import { useCallback, useEffect, useRef, useState } from 'react'

interface UseSpeechRecognitionOptions {
  onTranscript?: (text: string) => void
}

interface SpeechRecognitionHook {
  isSupported: boolean
  isListening: boolean
  transcript: string
  interimTranscript: string
  error: string | null
  startListening: () => void
  stopListening: () => void
  resetTranscript: () => void
}

interface SpeechRecognitionEvent {
  results: SpeechRecognitionResultList
  resultIndex: number
}

interface SpeechRecognitionErrorEvent {
  error: string
  message?: string
}

type SpeechRecognitionInstance = {
  continuous: boolean
  interimResults: boolean
  lang: string
  start: () => void
  stop: () => void
  abort: () => void
  onresult: ((event: SpeechRecognitionEvent) => void) | null
  onerror: ((event: SpeechRecognitionErrorEvent) => void) | null
  onend: (() => void) | null
  onstart: (() => void) | null
}

function getSpeechRecognitionConstructor(): (new () => SpeechRecognitionInstance) | null {
  const w = window as unknown as Record<string, unknown>
  const Ctor = w.SpeechRecognition ?? w.webkitSpeechRecognition
  return (Ctor as new () => SpeechRecognitionInstance) ?? null
}

export function useSpeechRecognition(options?: UseSpeechRecognitionOptions): SpeechRecognitionHook {
  const [isSupported] = useState(() => getSpeechRecognitionConstructor() !== null)
  const [isListening, setIsListening] = useState(false)
  const [transcript, setTranscript] = useState('')
  const [interimTranscript, setInterimTranscript] = useState('')
  const [error, setError] = useState<string | null>(null)
  const recognitionRef = useRef<SpeechRecognitionInstance | null>(null)
  const mountedRef = useRef(true)
  const onTranscriptRef = useRef(options?.onTranscript)

  useEffect(() => {
    onTranscriptRef.current = options?.onTranscript
  }, [options?.onTranscript])

  // Track mounted state & clean up handlers/abort on unmount
  useEffect(() => {
    mountedRef.current = true
    return () => {
      mountedRef.current = false
      if (recognitionRef.current) {
        const ref = recognitionRef.current
        recognitionRef.current = null
        ref.onresult = null
        ref.onerror = null
        ref.onend = null
        ref.onstart = null
        try { ref.abort() } catch { /* ignore */ }
      }
    }
  }, [])

  const startListening = useCallback(() => {
    const Ctor = getSpeechRecognitionConstructor()
    if (!Ctor) {
      setError('Speech recognition is not supported in this browser.')
      return
    }

    // Clean up any existing instance first
    if (recognitionRef.current) {
      const ref = recognitionRef.current
      recognitionRef.current = null
      ref.onresult = null
      ref.onerror = null
      ref.onend = null
      ref.onstart = null
      try { ref.abort() } catch { /* ignore */ }
    }

    setError(null)
    setInterimTranscript('')

    const recognition = new Ctor()
    recognition.continuous = false
    recognition.interimResults = true
    recognition.lang = 'en-US'

    recognition.onstart = () => {
      if (mountedRef.current) setIsListening(true)
    }

    recognition.onresult = (event: SpeechRecognitionEvent) => {
      if (!mountedRef.current) return
      let finalText = ''
      let interimText = ''
      for (let i = 0; i < event.results.length; i++) {
        const result = event.results[i]
        const text = result[0]?.transcript ?? ''
        if (result.isFinal) {
          finalText += text
        } else {
          interimText += text
        }
      }
      if (finalText.trim()) {
        const cleanText = finalText.trim()
        setTranscript((prev) => (prev ? `${prev} ${cleanText}` : cleanText))
        onTranscriptRef.current?.(cleanText)
      }
      setInterimTranscript(interimText)
    }

    recognition.onerror = (event: SpeechRecognitionErrorEvent) => {
      if (!mountedRef.current) return
      if (event.error === 'aborted' || event.error === 'no-speech') return
      setError(`Speech recognition error: ${event.error}`)
      setIsListening(false)
      setInterimTranscript('')
    }

    recognition.onend = () => {
      if (!mountedRef.current) return
      setIsListening(false)
      setInterimTranscript('')
      if (recognitionRef.current) {
        const ref = recognitionRef.current
        recognitionRef.current = null
        ref.onresult = null
        ref.onerror = null
        ref.onend = null
        ref.onstart = null
      }
    }

    recognitionRef.current = recognition

    try {
      recognition.start()
    } catch {
      setError('Failed to start speech recognition.')
      setIsListening(false)
      setInterimTranscript('')
      recognitionRef.current = null
    }
  }, [])

  const stopListening = useCallback(() => {
    if (recognitionRef.current) {
      const ref = recognitionRef.current
      recognitionRef.current = null
      ref.onresult = null
      ref.onerror = null
      ref.onend = null
      ref.onstart = null
      try { ref.stop() } catch { /* ignore */ }
    }
    setIsListening(false)
    setInterimTranscript('')
  }, [])

  const resetTranscript = useCallback(() => {
    setTranscript('')
    setInterimTranscript('')
    setError(null)
  }, [])

  return {
    isSupported,
    isListening,
    transcript,
    interimTranscript,
    error,
    startListening,
    stopListening,
    resetTranscript,
  }
}
