import { useEffect, useRef, useState } from 'react'
import type { AlertAnalysisDto } from '@/types'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card'
import { cn } from '@/lib/utils'
import { AiProgressExperience } from './AiProgressExperience'
import {
  AlertTriangle,
  Brain,
  CheckCircle2,
  HeartPulse,
  Siren,
  Flame,
  Users,
  Clock,
  TrendingUp,
  ShieldAlert,
  FileText,
  Radio,
  RotateCcw,
  XCircle,
} from 'lucide-react'

interface AiAnalysisPanelProps {
  analysis: AlertAnalysisDto | null | undefined
  isLoading?: boolean
  error?: string | null
  className?: string
  compact?: boolean
  onRetry?: () => void
  onCancel?: () => void
  showSuccessBanner?: boolean
}

function getSeverityStyle(severity: string) {
  const s = severity.toLowerCase()
  if (s === 'critical') return { variant: 'destructive' as const, className: 'bg-red-600' }
  if (s === 'high') return { variant: 'fire' as const, className: '' }
  if (s === 'medium') return { variant: 'warning' as const, className: '' }
  return { variant: 'success' as const, className: '' }
}

function getPriorityStyle(priority: string) {
  const p = priority.toLowerCase()
  if (p === 'critical' || p === 'immediate') return { variant: 'destructive' as const, className: 'bg-red-600' }
  if (p === 'high' || p === 'urgent') return { variant: 'fire' as const, className: '' }
  if (p === 'medium' || p === 'moderate') return { variant: 'warning' as const, className: '' }
  return { variant: 'success' as const, className: '' }
}

function getConfidenceStyle(confidence: number) {
  if (confidence >= 85) return 'success' as const
  if (confidence >= 60) return 'warning' as const
  return 'destructive' as const
}

function ErrorPanel({
  error,
  onRetry,
  onCancel,
}: {
  error: string
  onRetry?: () => void
  onCancel?: () => void
}) {
  return (
    <Card className="border-amber-200/80 bg-amber-50/60 dark:border-amber-900/60 dark:bg-amber-950/30 overflow-hidden animate-in fade-in duration-300">
      <CardHeader className="border-b border-amber-200/70 bg-amber-100/50 dark:border-amber-900/50 dark:bg-amber-950/50 py-4 px-6">
        <div className="flex items-center gap-2.5 text-amber-900 dark:text-amber-100">
          <AlertTriangle className="h-5 w-5 shrink-0 text-amber-600 dark:text-amber-400" />
          <p className="text-sm font-bold tracking-wide">Unable to analyze emergency.</p>
        </div>
      </CardHeader>
      <CardContent className="p-6 space-y-4">
        <p className="text-xs text-amber-800 dark:text-amber-200 leading-relaxed font-medium">
          {error}
        </p>
        <div className="flex flex-wrap gap-3 pt-2">
          {onRetry && (
            <Button
              onClick={onRetry}
              variant="default"
              size="sm"
              className="gap-1.5 bg-amber-600 hover:bg-amber-700 text-white shadow-sm font-semibold"
            >
              <RotateCcw className="h-3.5 w-3.5" />
              Retry
            </Button>
          )}
          {onCancel && (
            <Button
              onClick={onCancel}
              variant="outline"
              size="sm"
              className="gap-1.5 border-amber-300 text-amber-900 hover:bg-amber-100/80 dark:border-amber-800 dark:text-amber-200 dark:hover:bg-amber-950/60 font-semibold"
            >
              <XCircle className="h-3.5 w-3.5" />
              Cancel
            </Button>
          )}
        </div>
      </CardContent>
    </Card>
  )
}

export function AiAnalysisPanel({
  analysis,
  isLoading,
  error,
  className,
  compact,
  onRetry,
  onCancel,
  showSuccessBanner = true,
}: AiAnalysisPanelProps) {
  const [showCompletionTransition, setShowCompletionTransition] = useState(false)
  const prevLoadingRef = useRef(isLoading)

  useEffect(() => {
    // When backend returns response (isLoading transitions from true to false while analysis exists)
    if (prevLoadingRef.current && !isLoading && analysis) {
      setShowCompletionTransition(true)
      const timer = setTimeout(() => {
        setShowCompletionTransition(false)
      }, 750)
      return () => clearTimeout(timer)
    }
    prevLoadingRef.current = isLoading
  }, [isLoading, analysis])

  if (isLoading || showCompletionTransition) {
    return <AiProgressExperience isComplete={!isLoading && showCompletionTransition} />
  }
  if (error) return <ErrorPanel error={error} onRetry={onRetry} onCancel={onCancel} />
  if (!analysis) return null

  const severityStyle = getSeverityStyle(analysis.severity)
  const priorityStyle = getPriorityStyle(analysis.priority)
  const confidencePercent = analysis.confidence > 1 ? analysis.confidence : Math.round(analysis.confidence * 100)
  const confidenceVariant = getConfidenceStyle(confidencePercent)

  return (
    <Card className={cn('border-slate-200/80 dark:border-slate-800 overflow-hidden animate-in fade-in zoom-in-98 duration-500 shadow-md', className)}>
      <CardHeader className="border-b border-slate-200/70 bg-gradient-to-r from-violet-50 via-indigo-50/70 to-emerald-50/40 dark:border-slate-800 dark:from-violet-950/40 dark:via-indigo-950/30 dark:to-emerald-950/20 py-4 px-6">
        <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
          <div className="flex items-center gap-3">
            <div className="flex h-10 w-10 shrink-0 items-center justify-center rounded-xl bg-violet-600 text-white shadow-lg shadow-violet-500/20">
              <Brain className="h-5 w-5" />
            </div>
            <div>
              <div className="flex flex-wrap items-center gap-2">
                <p className="text-xs font-bold uppercase tracking-[0.18em] text-violet-600 dark:text-violet-400">Google Gemma 4 Emergency Analysis</p>
                {showSuccessBanner && (
                  <span className="inline-flex items-center gap-1 rounded-full bg-emerald-100 px-2.5 py-0.5 text-[11px] font-bold text-emerald-800 dark:bg-emerald-950/90 dark:text-emerald-300 border border-emerald-300/70 dark:border-emerald-800/70 shadow-2xs">
                    <CheckCircle2 className="h-3 w-3 text-emerald-600 dark:text-emerald-400" />
                    ✓ Gemma Analysis Complete
                  </span>
                )}
              </div>
              <CardTitle className="text-lg mt-0.5 font-bold">{analysis.classification}</CardTitle>
            </div>
          </div>
          <Badge variant={confidenceVariant} className="text-sm px-3 py-1 font-mono font-bold self-start sm:self-center shadow-sm">
            {confidencePercent}% Confidence
          </Badge>
        </div>
      </CardHeader>

      <CardContent className="space-y-5 p-4 sm:p-6">
        {/* Top badges */}
        <div className="flex flex-wrap gap-2">
          <Badge variant={severityStyle.variant} className={cn('gap-1 px-3 py-1 font-semibold', severityStyle.className)}>
            <AlertTriangle className="h-3.5 w-3.5" />
            {analysis.severity} Severity
          </Badge>
          <Badge variant={priorityStyle.variant} className={cn('gap-1 px-3 py-1 font-semibold', priorityStyle.className)}>
            <Siren className="h-3.5 w-3.5" />
            {analysis.priority} Priority
          </Badge>
          <Badge variant={analysis.requiresImmediateEvacuation ? 'destructive' : 'success'} className="gap-1 px-3 py-1 font-semibold">
            {analysis.requiresImmediateEvacuation ? <Flame className="h-3.5 w-3.5" /> : <CheckCircle2 className="h-3.5 w-3.5" />}
            {analysis.requiresImmediateEvacuation ? 'Evacuation Required' : 'No Evacuation'}
          </Badge>
          {analysis.responseUrgency && (
            <Badge variant="secondary" className="gap-1 px-3 py-1 font-semibold">
              <Clock className="h-3.5 w-3.5" />
              {analysis.responseUrgency}
            </Badge>
          )}
        </div>

        {/* Incident summary */}
        <div className="rounded-xl border border-slate-200/80 bg-slate-50/80 p-4 dark:border-slate-800 dark:bg-slate-900/50 shadow-2xs">
          <div className="mb-2 flex items-center gap-2 text-xs font-bold uppercase tracking-[0.18em] text-slate-600 dark:text-slate-400">
            <FileText className="h-3.5 w-3.5 text-violet-600 dark:text-violet-400" />
            Incident Summary
          </div>
          <p className="text-sm leading-relaxed text-slate-700 dark:text-slate-300 font-medium">{analysis.incidentSummary}</p>
        </div>

        {/* Dispatcher brief */}
        <div className="rounded-xl border border-violet-200/80 bg-violet-50/60 p-4 dark:border-violet-900/60 dark:bg-violet-950/30 shadow-2xs">
          <div className="mb-2 flex items-center gap-2 text-xs font-bold uppercase tracking-[0.18em] text-violet-700 dark:text-violet-300">
            <Radio className="h-3.5 w-3.5 text-violet-600 dark:text-violet-400" />
            Dispatcher Brief
          </div>
          <p className="text-sm leading-relaxed text-violet-900 dark:text-violet-100 font-medium">{analysis.dispatcherBrief}</p>
        </div>

        {!compact && (
          <>
            {/* Hazards */}
            {analysis.hazards.length > 0 && (
              <Section icon={AlertTriangle} label="Identified Hazards">
                <div className="flex flex-wrap gap-2">
                  {analysis.hazards.map((h) => (
                    <Badge key={h} variant="destructive" className="bg-red-100 text-red-800 dark:bg-red-950/80 dark:text-red-200 font-medium">
                      {h}
                    </Badge>
                  ))}
                </div>
              </Section>
            )}

            {/* Recommended response units */}
            {analysis.recommendedUnits.length > 0 && (
              <Section icon={Users} label="Recommended Response Units">
                <div className="flex flex-wrap gap-2">
                  {analysis.recommendedUnits.map((u) => (
                    <Badge key={u} variant="medical" className="bg-blue-100 text-blue-800 dark:bg-blue-950/80 dark:text-blue-200 font-medium">
                      {u}
                    </Badge>
                  ))}
                </div>
              </Section>
            )}

            {/* First Aid */}
            {analysis.firstAidSteps.length > 0 && (
              <Section icon={HeartPulse} label="Immediate First Aid">
                <ol className="list-inside list-decimal space-y-1.5 text-sm text-slate-700 dark:text-slate-300 font-medium">
                  {analysis.firstAidSteps.map((step, i) => (
                    <li key={i} className="leading-relaxed">{step}</li>
                  ))}
                </ol>
              </Section>
            )}

            {/* Likely causes */}
            {analysis.likelyCauses && analysis.likelyCauses.length > 0 && (
              <Section icon={TrendingUp} label="Likely Causes">
                <ul className="list-inside list-disc space-y-1 text-sm text-slate-700 dark:text-slate-300 font-medium">
                  {analysis.likelyCauses.map((c) => <li key={c}>{c}</li>)}
                </ul>
              </Section>
            )}

            {/* Escalation risks */}
            {analysis.escalationRisks && analysis.escalationRisks.length > 0 && (
              <Section icon={TrendingUp} label="Escalation Risks">
                <ul className="list-inside list-disc space-y-1 text-sm text-slate-700 dark:text-slate-300 font-medium">
                  {analysis.escalationRisks.map((r) => <li key={r}>{r}</li>)}
                </ul>
              </Section>
            )}

            {/* Responder precautions */}
            {analysis.responderPrecautions && analysis.responderPrecautions.length > 0 && (
              <Section icon={ShieldAlert} label="Responder Precautions">
                <ul className="list-inside list-disc space-y-1 text-sm text-slate-700 dark:text-slate-300 font-medium">
                  {analysis.responderPrecautions.map((p) => <li key={p}>{p}</li>)}
                </ul>
              </Section>
            )}
          </>
        )}
      </CardContent>
    </Card>
  )
}

function Section({
  icon: Icon,
  label,
  children,
}: {
  icon: React.ComponentType<{ className?: string }>
  label: string
  children: React.ReactNode
}) {
  return (
    <div className="space-y-2">
      <div className="flex items-center gap-2 text-xs font-bold uppercase tracking-[0.18em] text-slate-600 dark:text-slate-400">
        <Icon className="h-3.5 w-3.5 text-violet-600 dark:text-violet-400" />
        {label}
      </div>
      {children}
    </div>
  )
}
