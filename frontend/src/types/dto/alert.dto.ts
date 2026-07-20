import type { AlertStatus } from '../enums/alert-status'
import type { AlertType } from '../enums/alert-type'
import type { AlertAnalysisDto } from './ai.dto'

export interface CreateAlertRequest {
  alertType: AlertType
  latitude: number
  longitude: number
  description?: string | null
  analysis?: AlertAnalysisDto | null
  alertId?: string | null
}

export interface AlertResponse {
  id: string
  studentId: string
  studentFullName: string
  alertType: AlertType
  latitude: number
  longitude: number
  alertStatus: AlertStatus
  confidenceScore: number
  reporterCount: number
  adminResponseDeadline: string
  lastReportedAt: string
  createdAt: string
  aiAnalysis?: AlertAnalysisDto | null
}

export interface AlertReporterDto {
  studentId: string
  studentFullName: string
  reportedAt: string
}

export interface AlertDetailsResponse {
  id: string
  studentId: string
  studentFullName: string
  alertType: AlertType
  latitude: number
  longitude: number
  alertStatus: AlertStatus
  confidenceScore: number
  adminResponseDeadline: string
  lastReportedAt: string
  createdAt: string
  reporters: AlertReporterDto[]
  aiAnalysis?: AlertAnalysisDto | null
}

export interface BroadcastAlertRequest {
  alertId: string
  alertType: AlertType
}

export interface AlertStatusChangePayload {
  alertId: string
  adminId: string
  acknowledgedAt?: string
  resolvedAt?: string
  closedAt?: string
}
