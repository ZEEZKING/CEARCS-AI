import { Button } from '@/components/ui/button'
import { Badge } from '@/components/ui/badge'
import { cn } from '@/lib/utils'
import { Mic, MicOff, Loader2 } from 'lucide-react'
import { useSpeechRecognition } from '@/hooks/useSpeechRecognition'

interface VoiceInputButtonProps {
  onTranscript: (text: string) => void
  className?: string
  disabled?: boolean
}

export function VoiceInputButton({ onTranscript, className, disabled }: VoiceInputButtonProps) {
  const {
    isSupported,
    isListening,
    interimTranscript,
    error,
    startListening,
    stopListening,
  } = useSpeechRecognition({ onTranscript })

  if (!isSupported) return null

  function handleToggle() {
    if (isListening) {
      stopListening()
    } else {
      startListening()
    }
  }

  return (
    <div className={cn('space-y-2', className)}>
      <div className="flex items-center gap-3">
        <Button
          type="button"
          variant={isListening ? 'destructive' : 'outline'}
          size="sm"
          onClick={handleToggle}
          disabled={disabled}
          className={cn(
            'gap-2 transition-all',
            isListening && 'animate-pulse shadow-lg shadow-red-500/25',
          )}
        >
          {isListening ? (
            <>
              <MicOff className="h-4 w-4" />
              Stop Recording
            </>
          ) : (
            <>
              <Mic className="h-4 w-4" />
              Voice Input
            </>
          )}
        </Button>

        {isListening && (
          <Badge variant="destructive" className="gap-1.5 animate-pulse">
            <Loader2 className="h-3 w-3 animate-spin" />
            Listening...
          </Badge>
        )}
      </div>

      {isListening && interimTranscript && (
        <div className="rounded-lg border border-violet-200 bg-violet-50/50 px-3 py-2 text-sm italic text-violet-700 dark:border-violet-900 dark:bg-violet-950/30 dark:text-violet-300">
          {interimTranscript}
        </div>
      )}

      {error && (
        <p className="text-xs text-destructive">{error}</p>
      )}
    </div>
  )
}
