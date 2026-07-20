import { useCallback, useEffect, useState } from 'react'
import { AlertApi, AiApi } from '@/api/services'
import { unwrapApiError } from '@/api/client'
import { EmergencyButton } from '@/features/student/components/EmergencyButton'
import { AiAnalysisPanel } from '@/features/ai/components/AiAnalysisPanel'
import { VoiceInputButton } from '@/features/ai/components/VoiceInputButton'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { Dialog, DialogContent, DialogHeader, DialogTitle } from '@/components/ui/dialog'
import { useGeolocation } from '@/hooks/useGeolocation'
import {
  selectStudentProfile,
  useAuthStore,
  useNotificationStore,
  useSignalRStore,
  useStudentStore,
} from '@/stores'
import { AlertType } from '@/types/enums/alert-type'
import { getAlertTypeLabel as getAlertTypeString } from '@/utils/enum-mappings'
import type { AlertAnalysisDto } from '@/types'

import {
  formatDateTime,
  getAlertStatusLabel,
  getAlertStatusVariant,
  getAlertTypeLabel,
} from '@/utils/alert-theme'
import { buildGoogleMapsUrl } from '@/utils/maps'
import { cn } from '@/lib/utils'
import { HubConnectionState } from '@microsoft/signalr'
import { MapPinned, Radio, Brain, ArrowLeft, CheckCircle2, Siren } from 'lucide-react'

type ReportStep = 'select' | 'describe' | 'analyzing' | 'review'

export function StudentDashboardPage() {
  const { requestLocation, isLoading: isLocating, latitude, longitude, accuracy } =
    useGeolocation()
  const connectionState = useSignalRStore((s) => s.connectionState)
  const notificationRegistered = useNotificationStore((s) => s.isRegistered)
  const lastSubmittedAlert = useStudentStore((s) => s.lastSubmittedAlert)
  const submissionState = useStudentStore((s) => s.submissionState)
  const activeEmergency = useStudentStore((s) => s.activeEmergency)
  const setSubmissionState = useStudentStore((s) => s.setSubmissionState)
  const setLastSubmittedAlert = useStudentStore((s) => s.setLastSubmittedAlert)
  const clearEmergency = useStudentStore((s) => s.clearEmergency)
  const [showToast, setShowToast] = useState(false)
  const [showDetailsModal, setShowDetailsModal] = useState(false)
  const [submissionNotice, setSubmissionNotice] = useState<{
    type: 'success' | 'error'
    message: string
  } | null>(null)

  // AI-enhanced reporting state
  const [reportStep, setReportStep] = useState<ReportStep>('select')
  const [selectedAlertType, setSelectedAlertType] = useState<AlertType | null>(null)
  const [description, setDescription] = useState('')
  const [aiAnalysis, setAiAnalysis] = useState<AlertAnalysisDto | null>(null)
  const [aiLoading, setAiLoading] = useState(false)
  const [aiError, setAiError] = useState<string | null>(null)
  const [draftAlertId, setDraftAlertId] = useState<string | null>(null)
  const [reportLocation, setReportLocation] = useState<{ latitude: number; longitude: number } | null>(null)

  useEffect(() => {
    if (activeEmergency) {
      setShowToast(true)
      const timer = setTimeout(() => {
        setShowToast(false)
      }, 8000)
      return () => clearTimeout(timer)
    } else {
      setShowToast(false)
      setShowDetailsModal(false)
    }
  }, [activeEmergency])

  useEffect(() => {
    if (!submissionNotice) return

    const timer = setTimeout(() => {
      setSubmissionNotice(null)
    }, 5000)

    return () => clearTimeout(timer)
  }, [submissionNotice])

  // Original quick-submit for long-press buttons (preserved)
  const submitAlert = useCallback(
    async (alertType: AlertType) => {
      setSubmissionState('locating')
      try {
        const currentLocation = await requestLocation()

        setSubmissionState('submitting')
        const { data } = await AlertApi.create({ alertType, latitude: currentLocation.latitude, longitude: currentLocation.longitude })
        setLastSubmittedAlert(data)
        setSubmissionState('success')
        setSubmissionNotice({ type: 'success', message: 'Alert sent successfully.' })
      } catch (error) {
        const message = unwrapApiError(error)
        setSubmissionState('error', message)
        setSubmissionNotice({ type: 'error', message })
      }
    },
    [requestLocation, setLastSubmittedAlert, setSubmissionState],
  )

  // Reset reporting flow on initial load / step transitions
  function handleSelectType(type: AlertType) {
    setSelectedAlertType(type)
    setReportStep('describe')
    setAiAnalysis(null)
    setAiError(null)
    setDraftAlertId(null)
  }

  // AI-enhanced flow: step 2 - analyze with AI
  async function handleAnalyze() {
    if (selectedAlertType === null || !description.trim()) return

    console.log('[AI Trace] Analyze button clicked. Payload:', { description: description.trim(), alertType: getAlertTypeString(selectedAlertType) })
    setReportStep('analyzing')
    setAiLoading(true)
    setAiError(null)

    try {
      const currentLocation = await requestLocation()
      setReportLocation(currentLocation)

      console.log('[AI Trace] Calling POST /api/ai/analyze with coordinates:', currentLocation)
      const { data } = await AiApi.analyze({
        description: description.trim(),
        alertType: getAlertTypeString(selectedAlertType),
        latitude: currentLocation.latitude,
        longitude: currentLocation.longitude,
      })

      console.log('[AI Trace] Frontend received response:', data)
      if (data.success && data.result) {
        setAiAnalysis({ ...data.result, isAvailable: true })
        setDraftAlertId(data.alertId ?? null)
        console.log('[AI Trace] Rendering panel with analysis result:', data.result, 'AlertId:', data.alertId)
      } else {
        setAiError(data.errorMessage ?? 'AI analysis returned no result.')
        setAiAnalysis(null)
        setDraftAlertId(null)
        console.warn('[AI Trace] AI analysis error or no result:', data.errorMessage)
      }
      setReportStep('review')
    } catch (error) {
      const message = unwrapApiError(error)
      console.error('[AI Trace] Error during AI analysis:', message, error)
      setAiError(message)
      // Still allow submission even if AI fails
      try {
        const loc = reportLocation ?? (await requestLocation())
        setReportLocation(loc)
      } catch {
        // location already set or will fail at submit
      }
      setReportStep('review')
    } finally {
      setAiLoading(false)
    }
  }

  // AI-enhanced flow: step 3 - submit using the standard AlertApi.create with optional description or draft alert activation
  async function handleSubmitWithAi() {
    if (selectedAlertType === null) return

    setSubmissionState('submitting')
    try {
      let loc = reportLocation
      if (!loc) {
        loc = await requestLocation()
        setReportLocation(loc)
      }

      const { data } = await AlertApi.create({
        alertType: selectedAlertType,
        latitude: loc.latitude,
        longitude: loc.longitude,
        alertId: draftAlertId ?? undefined,
        description: draftAlertId ? undefined : description.trim() || undefined,
        analysis: draftAlertId ? undefined : aiAnalysis || undefined,
      })
      setLastSubmittedAlert(data)
      setSubmissionState('success')
      setSubmissionNotice({ type: 'success', message: 'AI-enhanced alert sent successfully.' })
      setTimeout(() => {
        resetReportFlow()
      }, 1200)
    } catch (error) {
      const message = unwrapApiError(error)
      setSubmissionState('error', message)
      setSubmissionNotice({ type: 'error', message })
    }
  }

  function resetReportFlow() {
    setReportStep('select')
    setSelectedAlertType(null)
    setDescription('')
    setAiAnalysis(null)
    setAiError(null)
    setDraftAlertId(null)
    setReportLocation(null)
  }

  const handleVoiceTranscript = useCallback((text: string) => {
    setDescription((prev) => (prev.trim() ? `${prev.trim()} ${text}` : text))
  }, [])

  const hasCoordinates = latitude !== null && longitude !== null
  const gpsStatus = hasCoordinates
    ? accuracy
      ? `Locked (${Math.round(accuracy)}m)`
      : 'Locked'
    : isLocating
      ? 'Acquiring...'
      : 'Not locked'
  const signalrStatus =
    connectionState === HubConnectionState.Connected
      ? 'Connected'
      : connectionState === HubConnectionState.Connecting
        ? 'Connecting'
        : connectionState === HubConnectionState.Reconnecting
          ? 'Reconnecting'
          : 'Disconnected'
  const notificationToken = useNotificationStore((s) => s.fcmToken)
  const deviceInfo = useNotificationStore((s) => s.deviceInfo)
  const pushStatus = notificationRegistered || deviceInfo?.token || notificationToken ? 'Registered' : 'Not registered'
  const user = useAuthStore((s) => s.user)
  const profile = selectStudentProfile(user)
  const telegramStatus =
    profile?.isTelegramLinked || profile?.telegramUsername ? 'Linked' : 'Not linked'

  const isBusy =
    submissionState === 'locating' || submissionState === 'submitting' || isLocating || aiLoading

  return (
    <div className="space-y-6">
      {/* Toast Notification */}
      {activeEmergency && showToast && (
        <div className="fixed bottom-6 right-6 z-50 w-full max-w-sm animate-in fade-in slide-in-from-bottom-5 duration-300">
          <div className="rounded-lg border border-destructive/40 bg-background/95 p-4 shadow-lg backdrop-blur-md dark:bg-zinc-900/95">
            <div className="flex items-start justify-between gap-3">
              <div className="flex items-center gap-2">
                <span className="flex h-2 w-2 rounded-full bg-red-600 animate-ping" />
                <h4 className="font-semibold text-destructive text-sm uppercase">
                  {getAlertTypeLabel(activeEmergency.alertType)} Emergency Broadcast
                </h4>
              </div>
              <button
                type="button"
                onClick={() => setShowToast(false)}
                className="text-muted-foreground hover:text-foreground text-xs font-medium"
              >
                ✕
              </button>
            </div>
            <p className="mt-1 text-xs text-muted-foreground">
              Campus emergency reported. Follow safety protocols immediately.
            </p>
            <div className="mt-3 flex items-center justify-end gap-2">
              <Button
                size="sm"
                variant="outline"
                className="h-7 text-xs"
                onClick={() => {
                  setShowToast(false)
                  setShowDetailsModal(true)
                }}
              >
                View Details
              </Button>
              <Button
                size="sm"
                variant="destructive"
                className="h-7 text-xs"
                onClick={() => {
                  setShowToast(false)
                  clearEmergency()
                }}
              >
                Dismiss
              </Button>
            </div>
          </div>
        </div>
      )}

      {submissionNotice && (
        <div className="fixed bottom-6 left-1/2 z-50 w-[calc(100%-1.5rem)] max-w-sm -translate-x-1/2 animate-in fade-in slide-in-from-bottom-5 duration-300 sm:left-auto sm:right-6 sm:translate-x-0">
          <div
            className={
              submissionNotice.type === 'success'
                ? 'rounded-lg border border-emerald-200 bg-emerald-50/95 p-4 shadow-lg backdrop-blur-md dark:border-emerald-900 dark:bg-emerald-950/95'
                : 'rounded-lg border border-destructive/40 bg-background/95 p-4 shadow-lg backdrop-blur-md dark:bg-zinc-900/95'
            }
          >
            <div className="flex items-start justify-between gap-3">
              <h4
                className={
                  submissionNotice.type === 'success'
                    ? 'text-sm font-semibold uppercase text-emerald-700 dark:text-emerald-200'
                    : 'text-sm font-semibold uppercase text-destructive'
                }
              >
                {submissionNotice.type === 'success' ? 'Success' : 'Error'}
              </h4>
              <button
                type="button"
                onClick={() => setSubmissionNotice(null)}
                className="text-xs font-medium text-muted-foreground hover:text-foreground"
              >
                ✕
              </button>
            </div>
            <p
              className={
                submissionNotice.type === 'success'
                  ? 'mt-1 text-xs text-emerald-700 dark:text-emerald-200'
                  : 'mt-1 text-xs text-muted-foreground'
              }
            >
              {submissionNotice.message}
            </p>
          </div>
        </div>
      )}

      {/* Emergency Details Modal */}
      <Dialog open={showDetailsModal} onOpenChange={setShowDetailsModal}>
        <DialogContent className="max-w-lg">
          <DialogHeader>
            <DialogTitle className="text-destructive flex items-center gap-2">
              <Radio className="h-5 w-5 animate-pulse text-destructive" />
              Campus Emergency Broadcast Details
            </DialogTitle>
          </DialogHeader>
          {activeEmergency && (
            <div className="space-y-4 pt-2">
              <div className="grid gap-3 sm:grid-cols-2">
                <StatItem label="Type" value={getAlertTypeLabel(activeEmergency.alertType)} />
                <StatItem
                  label="Location"
                  value={`${activeEmergency.latitude.toFixed(4)}, ${activeEmergency.longitude.toFixed(4)}`}
                />
                <StatItem
                  label="Broadcasted"
                  value={formatDateTime(
                    activeEmergency.broadcastedAt ||
                      (activeEmergency as unknown as Record<string, unknown>).createdAt ||
                      (activeEmergency as unknown as Record<string, unknown>).timestamp ||
                      (activeEmergency as unknown as Record<string, unknown>).reportedAt,
                  )}
                />
                <StatItem label="Mode" value={activeEmergency.autoEscalated ? 'Escalated' : 'Live'} />
              </div>
              <p className="text-sm text-muted-foreground bg-muted p-3 rounded-md border">
                <strong>Safety Instruction:</strong> A {getAlertTypeLabel(activeEmergency.alertType)} emergency is active on campus. Please follow all evacuation routes and security directives immediately.
              </p>
              <div className="flex flex-wrap gap-3 pt-2 justify-end">
                <Button asChild variant="outline">
                  <a
                    href={buildGoogleMapsUrl(activeEmergency.latitude, activeEmergency.longitude)}
                    target="_blank"
                    rel="noreferrer"
                  >
                    <MapPinned className="mr-2 h-4 w-4" />
                    View on Google Maps
                  </a>
                </Button>
                <Button
                  variant="secondary"
                  onClick={() => {
                    setShowDetailsModal(false)
                    clearEmergency()
                  }}
                >
                  Dismiss Emergency
                </Button>
              </div>
            </div>
          )}
        </DialogContent>
      </Dialog>

      <div className="grid gap-4 lg:grid-cols-[1.15fr_0.85fr]">
        <Card className="overflow-hidden border-slate-200/70 shadow-sm dark:border-slate-800">
          <CardHeader className="space-y-3 border-b border-slate-200/70 bg-slate-50/80 dark:border-slate-800 dark:bg-slate-900/40">
            <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-2">
              <CardTitle className="text-2xl">Emergency Reporting</CardTitle>
              <div className="inline-flex items-center gap-2 rounded-full border border-violet-200/80 bg-violet-50/70 px-3 py-1 text-xs font-semibold text-violet-700 dark:border-violet-800/80 dark:bg-violet-950/50 dark:text-violet-300 w-fit">
                <Brain className="h-3.5 w-3.5 text-violet-600 dark:text-violet-400" />
                <span>
                  {reportStep === 'select' && 'Step 1 of 5 • Choose Emergency Type'}
                  {reportStep === 'describe' && 'Step 2 of 5 • Describe the Emergency'}
                  {reportStep === 'analyzing' && 'Step 3 of 5 • Gemma 4 Analyzing Incident'}
                  {reportStep === 'review' && submissionState !== 'submitting' && submissionState !== 'success' && 'Step 4 of 5 • Review AI Assessment'}
                  {reportStep === 'review' && (submissionState === 'submitting' || submissionState === 'success') && 'Step 5 of 5 • Submit Emergency Report'}
                </span>
              </div>
            </div>
            <CardDescription className="text-sm">
              {reportStep === 'select'
                ? 'Press and hold a button for 1.5 seconds for quick report, or tap to start an AI-assisted report with Google Gemma 4.'
                : reportStep === 'describe'
                  ? 'Describe what happened. Google Gemma 4 will analyze the incident, assess severity, identify hazards, recommend responders, and generate first-aid guidance before you submit.'
                  : reportStep === 'analyzing'
                    ? 'Google Gemma 4 is actively analyzing your incident and formulating response recommendations...'
                    : 'Review Google Gemma 4\'s emergency assessment before submitting your report.'}
            </CardDescription>
          </CardHeader>
          <CardContent className="space-y-5 p-4 sm:p-6">
            {/* Step 1: Select emergency type */}
            {reportStep === 'select' && (
              <>
                <div className="grid gap-4">
                  <EmergencyButton
                    alertType={AlertType.Fire}
                    label="FIRE"
                    disabled={isBusy}
                    onActivate={() => void submitAlert(AlertType.Fire)}
                    onTap={() => handleSelectType(AlertType.Fire)}
                  />
                  <EmergencyButton
                    alertType={AlertType.Medical}
                    label="MEDICAL"
                    disabled={isBusy}
                    onActivate={() => void submitAlert(AlertType.Medical)}
                    onTap={() => handleSelectType(AlertType.Medical)}
                  />
                  <EmergencyButton
                    alertType={AlertType.Security}
                    label="SECURITY"
                    disabled={isBusy}
                    onActivate={() => void submitAlert(AlertType.Security)}
                    onTap={() => handleSelectType(AlertType.Security)}
                  />
                </div>

                {/* AI-enhanced guidance banner */}
                <div className="rounded-xl border border-violet-200/70 bg-violet-50/30 p-4 dark:border-violet-900/50 dark:bg-violet-950/20">
                  <div className="mb-2 flex items-center gap-2">
                    <Brain className="h-4 w-4 text-violet-600 dark:text-violet-400" />
                    <p className="text-xs font-semibold uppercase tracking-[0.18em] text-violet-600 dark:text-violet-400">
                      AI-Assisted Emergency Reporting
                    </p>
                  </div>
                  <p className="text-sm text-muted-foreground leading-relaxed">
                    <strong>Tap</strong> any emergency button above to open the AI-assisted reporting workflow. Google Gemma 4 will analyze your incident, assess severity, identify hazards, recommend responders, and generate first-aid guidance.<br />
                    <strong>Hold for 1.5s</strong> to immediately dispatch an emergency alert without AI analysis.
                  </p>
                </div>
              </>
            )}

            {/* Step 2: Describe the emergency */}
            {reportStep === 'describe' && selectedAlertType !== null && (
              <div className="space-y-4">
                <div className="flex items-center gap-2">
                  <Button variant="ghost" size="sm" onClick={resetReportFlow} className="gap-1.5">
                    <ArrowLeft className="h-4 w-4" />
                    Back
                  </Button>
                  <Badge
                    variant={
                      selectedAlertType === AlertType.Fire
                        ? 'fire'
                        : selectedAlertType === AlertType.Medical
                          ? 'medical'
                          : 'security'
                    }
                  >
                    {getAlertTypeLabel(selectedAlertType)}
                  </Badge>
                </div>

                <div className="space-y-2">
                  <label htmlFor="emergency-description" className="text-sm font-medium text-slate-700 dark:text-slate-300">
                    Describe the emergency
                  </label>
                  <p className="text-xs text-muted-foreground leading-relaxed">
                    Describe what happened. Google Gemma 4 will analyze the incident, assess severity, identify hazards, recommend responders, and generate first-aid guidance before you submit.
                  </p>
                  <textarea
                    id="emergency-description"
                    value={description}
                    onChange={(e) => setDescription(e.target.value)}
                    placeholder="What is happening? Where exactly? Are there injuries? Describe the situation..."
                    className="min-h-[120px] w-full rounded-xl border border-slate-300 bg-white px-4 py-3 text-sm shadow-sm transition-colors placeholder:text-slate-400 focus:border-violet-500 focus:outline-none focus:ring-2 focus:ring-violet-500/20 dark:border-slate-700 dark:bg-slate-950 dark:placeholder:text-slate-500 dark:focus:border-violet-400"
                    rows={5}
                  />
                </div>

                <VoiceInputButton
                  onTranscript={handleVoiceTranscript}
                  disabled={isBusy}
                />

                <div className="flex items-center gap-3 pt-2">
                  <Button
                    onClick={() => void handleAnalyze()}
                    disabled={!description.trim() || isBusy}
                    className="gap-2 bg-violet-600 text-white shadow-md hover:bg-violet-700 font-semibold px-5"
                  >
                    <Brain className="h-4 w-4" />
                    Analyze with Google Gemma 4
                  </Button>
                  <p className="text-xs text-muted-foreground font-medium">
                    Google Gemma 4 will process your report using local inference
                  </p>
                </div>
              </div>
            )}

            {/* Step 3: Analyzing (loading) */}
            {reportStep === 'analyzing' && (
              <div className="space-y-4">
                <AiAnalysisPanel analysis={null} isLoading={true} />
              </div>
            )}

            {/* Step 4: Review AI analysis and submit */}
            {reportStep === 'review' && (
              <div className="space-y-4">
                <div className="flex items-center gap-2">
                  <Button variant="ghost" size="sm" onClick={() => setReportStep('describe')} className="gap-1.5 font-medium">
                    <ArrowLeft className="h-4 w-4" />
                    Edit Description
                  </Button>
                  {selectedAlertType !== null && (
                    <Badge
                      variant={
                        selectedAlertType === AlertType.Fire
                          ? 'fire'
                          : selectedAlertType === AlertType.Medical
                            ? 'medical'
                            : 'security'
                      }
                    >
                      {getAlertTypeLabel(selectedAlertType)}
                    </Badge>
                  )}
                </div>

                {/* Description preview */}
                <div className="rounded-xl border border-slate-200/70 bg-slate-50/70 p-4 dark:border-slate-800 dark:bg-slate-900/40">
                  <p className="mb-1 text-xs font-semibold uppercase tracking-[0.18em] text-slate-500 dark:text-slate-400">Your Description</p>
                  <p className="text-sm text-slate-700 dark:text-slate-300 font-medium">{description}</p>
                </div>

                {/* AI Analysis Panel */}
                <AiAnalysisPanel
                  analysis={aiAnalysis}
                  isLoading={aiLoading}
                  error={aiError}
                  onRetry={() => void handleAnalyze()}
                  onCancel={resetReportFlow}
                />

                {/* Submit button (only when AI succeeded and no error) */}
                {!aiError && (
                  <div className="flex flex-wrap items-center gap-3 pt-2">
                    <Button
                      onClick={() => void handleSubmitWithAi()}
                      disabled={submissionState === 'submitting' || submissionState === 'success'}
                      className={cn(
                        'gap-2 text-white shadow-lg font-bold px-6 py-6 text-base transition-all duration-300',
                        submissionState === 'success'
                          ? 'bg-emerald-600 hover:bg-emerald-700'
                          : 'bg-red-600 hover:bg-red-700 animate-pulse'
                      )}
                      size="lg"
                    >
                      {submissionState === 'submitting' ? (
                        <>
                          <div className="h-4 w-4 animate-spin rounded-full border-2 border-white border-t-transparent" />
                          Submitting emergency report...
                        </>
                      ) : submissionState === 'success' ? (
                        <>
                          <CheckCircle2 className="h-5 w-5" />
                          ✅ Emergency Report Submitted
                        </>
                      ) : (
                        <>
                          <Siren className="h-5 w-5" />
                          🚨 Submit Emergency Report
                        </>
                      )}
                    </Button>
                    <Button
                      variant="outline"
                      onClick={resetReportFlow}
                      disabled={submissionState === 'submitting' || submissionState === 'success'}
                      className="py-6 px-6 font-semibold"
                    >
                      Cancel
                    </Button>
                  </div>
                )}
              </div>
            )}

            {/* Status pills (always visible in select step) */}
            {reportStep === 'select' && (
              <>
                <div className="grid gap-3 sm:grid-cols-3">
                  <StatusPill
                    label="GPS"
                    value={hasCoordinates ? 'Locked' : 'Idle'}
                    tone={hasCoordinates ? 'success' : 'secondary'}
                  />
                  <StatusPill
                    label="SignalR"
                    value={connectionState}
                    tone={connectionState === HubConnectionState.Connected ? 'success' : 'warning'}
                  />
                  <StatusPill
                    label="Submission"
                    value={submissionState}
                    tone={submissionState === 'success' ? 'success' : submissionState === 'error' ? 'destructive' : 'secondary'}
                  />
                </div>

                <div className="grid gap-3 rounded-2xl border border-slate-200/70 bg-slate-50/70 p-4 text-sm text-slate-700 dark:border-slate-800 dark:bg-slate-900/40 dark:text-slate-300 sm:grid-cols-3">
                  <Metric label="Latitude" value={latitude?.toFixed(6) ?? '—'} />
                  <Metric label="Longitude" value={longitude?.toFixed(6) ?? '—'} />
                  <Metric label="Accuracy" value={accuracy ? `${Math.round(accuracy)}m` : '—'} />
                </div>

                {(submissionState === 'locating' || submissionState === 'submitting') && (
                  <div className="inline-flex items-center gap-2 rounded-full border border-blue-200 bg-blue-50 px-4 py-2 text-sm text-blue-700 dark:border-blue-900 dark:bg-blue-950/40 dark:text-blue-200">
                    <Radio className="h-4 w-4 animate-pulse" />
                    {submissionState === 'locating' ? 'Acquiring GPS location...' : 'Sending alert...'}
                  </div>
                )}
              </>
            )}
          </CardContent>
        </Card>

        <div className="space-y-3">
          <CompactStatusCard label="SignalR" value={signalrStatus} tone={signalrTone(signalrStatus)} />
          <CompactStatusCard label="Push Registration" value={pushStatus} tone={pushTone(pushStatus)} />
          <CompactStatusCard label="Telegram" value={telegramStatus} tone={telegramTone(telegramStatus)} />
          <CompactStatusCard label="GPS" value={gpsStatus} tone={gpsTone(gpsStatus)} />

          <Card>
            <CardHeader>
              <CardTitle className="text-lg">Last Emergency</CardTitle>
            </CardHeader>
            <CardContent className="space-y-3 text-sm">
              {lastSubmittedAlert ? (
                <>
                  <div className="flex flex-wrap gap-2">
                    <Badge
                      variant={
                        lastSubmittedAlert.alertType === AlertType.Fire
                          ? 'fire'
                          : lastSubmittedAlert.alertType === AlertType.Medical
                            ? 'medical'
                            : 'security'
                      }
                    >
                      {getAlertTypeLabel(lastSubmittedAlert.alertType)}
                    </Badge>
                    <Badge variant={getAlertStatusVariant(lastSubmittedAlert.alertStatus)}>
                      {getAlertStatusLabel(lastSubmittedAlert.alertStatus)}
                    </Badge>
                  </div>
                  <StatItem label="Confidence" value={lastSubmittedAlert.confidenceScore.toFixed(1)} />
                  <StatItem label="Reporters" value={String(lastSubmittedAlert.reporterCount)} />
                  <StatItem label="Submitted" value={formatDateTime(lastSubmittedAlert.createdAt)} />
                </>
              ) : (
                <p className="text-muted-foreground">No alert submitted yet.</p>
              )}
            </CardContent>
          </Card>
        </div>
      </div>
    </div>
  )
}

function CompactStatusCard({
  label,
  value,
  tone,
}: {
  label: string
  value: string
  tone: 'success' | 'warning' | 'secondary' | 'destructive'
}) {
  return (
    <Card className="flex items-center justify-between p-3.5 shadow-sm transition-all hover:shadow">
      <span className="text-xs font-semibold uppercase tracking-[0.15em] text-slate-500 dark:text-slate-400">
        {label}
      </span>
      <Badge variant={tone}>{value}</Badge>
    </Card>
  )
}

function StatusPill({
  label,
  value,
  tone,
}: {
  label: string
  value: string
  tone: 'success' | 'warning' | 'secondary' | 'destructive'
}) {
  return (
    <div className="rounded-2xl border border-slate-200/70 bg-white p-4 shadow-sm dark:border-slate-800 dark:bg-slate-950">
      <p className="text-xs uppercase tracking-[0.2em] text-slate-500 dark:text-slate-400">{label}</p>
      <Badge variant={tone} className="mt-3">
        {value}
      </Badge>
    </div>
  )
}

function Metric({ label, value }: { label: string; value: string }) {
  return (
    <div>
      <p className="text-xs uppercase tracking-[0.18em] text-slate-500 dark:text-slate-400">{label}</p>
      <p className="mt-1 font-medium text-slate-900 dark:text-white">{value}</p>
    </div>
  )
}

function StatItem({ label, value }: { label: string; value: string }) {
  return (
    <div className="rounded-xl border border-slate-200/70 bg-white p-3 dark:border-slate-800 dark:bg-slate-950">
      <p className="text-xs uppercase tracking-[0.18em] text-slate-500 dark:text-slate-400">{label}</p>
      <p className="mt-1 text-sm font-medium text-slate-900 dark:text-white">{value}</p>
    </div>
  )
}

function gpsTone(value: string) {
  if (value.startsWith('Locked')) return 'success'
  if (value === 'Acquiring') return 'warning'
  return 'secondary'
}

function signalrTone(value: string) {
  if (value === 'Connected') return 'success'
  if (value === 'Connecting' || value === 'Reconnecting') return 'warning'
  return 'secondary'
}

function pushTone(value: string) {
  if (value === 'Registered') return 'success'
  return 'secondary'
}

function telegramTone(value: string) {
  if (value === 'Linked' || value.startsWith('Linked')) return 'success'
  return 'secondary'
}
