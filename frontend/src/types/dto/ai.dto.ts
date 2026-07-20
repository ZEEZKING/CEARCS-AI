/**
 * Matches: CEARCS.Application.Features.AI.DTOs.EmergencyAnalysisRequest
 * Endpoint: POST /api/ai/analyze
 */
export interface EmergencyAnalysisRequest {
  description: string
  alertType?: string | null
  latitude?: number | null
  longitude?: number | null
}

/**
 * Matches: CEARCS.Application.Features.AI.DTOs.EmergencyAnalysisResult
 * Nested inside EmergencyAnalysisResponse.result
 */
export interface EmergencyAnalysisResult {
  classification: string
  severity: string
  confidence: number
  priority: string
  hazards: string[]
  firstAidSteps: string[]
  incidentSummary: string
  dispatcherBrief: string
  recommendedUnits: string[]
  requiresImmediateEvacuation: boolean
  suggestedCategory: string
  likelyCauses?: string[] | null
  escalationRisks?: string[] | null
  responderPrecautions?: string[] | null
  responseUrgency?: string | null
}

/**
 * Matches: CEARCS.Application.Features.AI.DTOs.EmergencyAnalysisResponse
 * Returned by POST /api/ai/analyze
 */
export interface EmergencyAnalysisResponse {
  success: boolean
  result: EmergencyAnalysisResult | null
  errorMessage?: string | null
  alertId?: string | null
}

/**
 * Matches: CEARCS.Application.Features.Alerts.DTOs.AlertAnalysisDto
 * Embedded in AlertResponse.aiAnalysis and AlertDetailsResponse.aiAnalysis
 */
export interface AlertAnalysisDto {
  classification: string
  severity: string
  confidence: number
  priority: string
  hazards: string[]
  firstAidSteps: string[]
  incidentSummary: string
  dispatcherBrief: string
  recommendedUnits: string[]
  requiresImmediateEvacuation: boolean
  suggestedCategory: string
  isAvailable: boolean
  likelyCauses?: string[] | null
  escalationRisks?: string[] | null
  responderPrecautions?: string[] | null
  responseUrgency?: string | null
}
