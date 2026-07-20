import { useEffect, useState } from 'react'
import { Card, CardContent, CardHeader } from '@/components/ui/card'
import { Brain, Cpu, Sparkles } from 'lucide-react'

const STAGES = [
  { text: '🧠 Understanding the emergency', sub: 'Parsing initial situation reports and detailed description' },
  { text: '📍 Identifying incident details', sub: 'Confirming campus geo-coordinates and building zone' },
  { text: '🚨 Assessing severity', sub: 'Evaluating threat level and required emergency protocol' },
  { text: '⚠️ Detecting hazards', sub: 'Detecting environmental risks and secondary dangers' },
  { text: '🚑 Preparing first-aid guidance', sub: 'Synthesizing immediate medical protocols and safety steps' },
  { text: '📢 Building dispatcher recommendations', sub: 'Drafting concise tactical summary for command kiosk' },
  { text: '✅ Finalizing AI response', sub: 'Completing Google Gemma 4 verification and response preparation' },
] as const

interface AiProgressExperienceProps {
  isComplete?: boolean
}

export function AiProgressExperience({ isComplete = false }: AiProgressExperienceProps) {
  const [stageIndex, setStageIndex] = useState(0)
  const [progress, setProgress] = useState(0)

  // Completion state machine: when isComplete becomes true, smoothly step progress 95% -> 100%
  useEffect(() => {
    if (!isComplete) return

    // Ensure stage is at Stage 7 (Finalizing analysis...) without restarting stage animation
    setStageIndex((prev) => Math.max(prev, STAGES.length - 1))

    // Step progress smoothly from current (e.g. 95%) to 100%: 95 -> 96 -> 97 -> 98 -> 99 -> 100
    const completionTimer = setInterval(() => {
      setProgress((prev) => {
        if (prev >= 100) return 100
        return Math.min(100, prev + 1)
      })
    }, 80)

    return () => clearInterval(completionTimer)
  }, [isComplete])

  // Active analysis state machine while waiting for backend:
  useEffect(() => {
    if (isComplete) return

    // Advance sequentially from Stage 1 to Stage 7.
    // Once Stage 7 is reached, remain on Stage 7 (never loop back to Stage 1).
    const stageTimer = setInterval(() => {
      setStageIndex((prev) => {
        if (prev < STAGES.length - 1) {
          return prev + 1
        }
        return prev
      })
    }, 5000)

    // Simulated progress: smooth asymptotic curve rising toward 95%, stopping at 95%
    const progressTimer = setInterval(() => {
      setProgress((prev) => {
        if (prev >= 95) return 95
        const remaining = 95 - prev
        const step = Math.max(0.15, remaining * 0.007)
        const next = prev + step
        return next >= 95 ? 95 : next
      })
    }, 200)

    return () => {
      clearInterval(stageTimer)
      clearInterval(progressTimer)
    }
  }, [isComplete])

  const currentStage = STAGES[stageIndex]
  const displayPercent = Math.round(progress)

  return (
    <Card className="border-slate-200/80 bg-white/95 shadow-lg backdrop-blur-sm transition-all duration-300 dark:border-slate-800 dark:bg-slate-900/95 overflow-hidden min-h-[260px] flex flex-col justify-between animate-in fade-in duration-300">
      <CardHeader className="border-b border-slate-200/70 bg-gradient-to-r from-violet-50 via-indigo-50/60 to-purple-50 dark:border-slate-800 dark:from-violet-950/40 dark:via-indigo-950/30 dark:to-purple-950/40 py-4 px-6">
        <div className="flex items-center justify-between gap-3">
          <div className="flex items-center gap-3">
            <div className="relative flex h-10 w-10 shrink-0 items-center justify-center rounded-xl bg-violet-600 text-white shadow-md shadow-violet-500/20">
              <Brain className="h-5 w-5 animate-pulse" />
              {displayPercent < 100 && (
                <span className="absolute -right-1 -top-1 flex h-3 w-3">
                  <span className="absolute inline-flex h-full w-full animate-ping rounded-full bg-violet-400 opacity-75" />
                  <span className="relative inline-flex h-3 w-3 rounded-full bg-violet-500" />
                </span>
              )}
            </div>
            <div>
              <div className="flex items-center gap-1.5">
                <Sparkles className="h-3.5 w-3.5 text-violet-600 dark:text-violet-400 animate-spin" style={{ animationDuration: '4s' }} />
                <p className="text-xs font-bold uppercase tracking-[0.18em] text-violet-600 dark:text-violet-400">
                  Google Gemma 4 Analyzing Emergency
                </p>
              </div>
              <p className="text-sm font-medium text-slate-800 dark:text-slate-200">
                {displayPercent === 100 ? 'Gemma Analysis Complete' : 'Google Gemma 4 Reasoning Active'}
              </p>
            </div>
          </div>
        </div>
      </CardHeader>

      <CardContent className="p-6 space-y-6 flex-1 flex flex-col justify-center">
        {/* Animated stage display */}
        <div key={stageIndex} className="space-y-2 animate-in fade-in slide-in-from-bottom-2 duration-300">
          <div className="flex items-center justify-between">
            <p className="text-lg font-semibold text-slate-800 dark:text-slate-100 flex items-center gap-2">
              {currentStage.text}
            </p>
            <span className="text-xs font-semibold text-violet-600 dark:text-violet-400">
              Stage {stageIndex + 1} of {STAGES.length}
            </span>
          </div>
          <p className="text-xs text-muted-foreground leading-relaxed">
            {currentStage.sub}
          </p>
        </div>

        {/* Animated Progress Bar */}
        <div className="space-y-2">
          <div className="flex items-center justify-between text-xs font-medium text-slate-600 dark:text-slate-400">
            <span className="flex items-center gap-1.5 font-mono text-[11px]">
              <Cpu className="h-3.5 w-3.5 text-violet-500 animate-pulse" />
              {displayPercent === 100 ? 'Inference finalized' : 'Processing inference...'}
            </span>
            <span className="font-mono font-bold text-violet-600 dark:text-violet-400">{displayPercent}%</span>
          </div>
          <div className="h-2.5 w-full overflow-hidden rounded-full bg-slate-100 dark:bg-slate-800/80 p-0.5 border border-slate-200/60 dark:border-slate-700/60">
            <div
              className="h-full rounded-full bg-gradient-to-r from-violet-500 via-indigo-500 to-purple-600 transition-all duration-300 ease-out shadow-sm"
              style={{ width: `${displayPercent}%` }}
            />
          </div>
          {/* Visual stage blocks */}
          <div className="flex gap-1.5 pt-1">
            {STAGES.map((_, idx) => (
              <div
                key={idx}
                className={`h-1.5 flex-1 rounded-full transition-all duration-300 ${
                  idx <= stageIndex || displayPercent === 100
                    ? 'bg-violet-600 dark:bg-violet-400 shadow-sm shadow-violet-500/30'
                    : 'bg-slate-200 dark:bg-slate-800'
                }`}
              />
            ))}
          </div>
        </div>
      </CardContent>
    </Card>
  )
}
