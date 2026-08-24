export type UserSession = {
  id: string;
  email: string;
  displayName: string;
  tenantId: string | null;
  roles: string[];
};

export type Overview = {
  total: number;
  averageRating: number;
  open: number;
  resolved: number;
  googleReviewLinkClicks: number;
};

export type FeedbackStatus = "New" | "InReview" | "Resolved" | "Archived";

export type FeedbackListItem = {
  id: string;
  rating: number;
  message: string | null;
  status: FeedbackStatus;
  createdAtUtc: string;
  resolvedAtUtc: string | null;
  locationId: string;
  locationName: string;
  touchpointId: string;
  touchpointName: string;
};

export type FeedbackPage = {
  page: number;
  pageSize: number;
  total: number;
  items: FeedbackListItem[];
};

export type FeedbackDetail = FeedbackListItem & {
  contactEmail: string | null;
  contactPhone: string | null;
  contactConsent: boolean;
  assignedToUserId: string | null;
  updatedAtUtc: string | null;
  categories: string[];
  notes: Array<{
    id: string;
    text: string;
    createdAtUtc: string;
    userId: string;
    displayName: string;
  }>;
};

export type Business = {
  id: string;
  name: string;
  slug: string;
  isActive: boolean;
  createdAtUtc: string;
};

export type Location = {
  id: string;
  businessId: string;
  name: string;
  googlePlaceId: string | null;
  whatsappNumber: string | null;
  isActive: boolean;
};

export type TouchpointType = "Table" | "Counter" | "Takeaway" | "Room" | "Other";

export type Touchpoint = {
  id: string;
  locationId: string;
  name: string;
  code: string;
  type: TouchpointType;
  isActive: boolean;
  createdAtUtc: string;
};

export type QrCodeRecord = {
  id: string;
  touchpointId: string;
  tokenPrefix: string;
  isActive: boolean;
  expiresAtUtc: string | null;
  revokedAtUtc: string | null;
  createdAtUtc: string;
};

export type CreatedQrCode = {
  id: string;
  touchpointId: string;
  tokenPrefix: string;
  expiresAtUtc: string | null;
  surveyUrl: string;
  note: string;
};

export type PublicSurvey = {
  business: { businessName: string };
  location: { locationId: string; locationName: string };
  touchpoint: {
    touchpointId: string;
    touchpointName: string;
    touchpointType: TouchpointType;
  };
  ratingScale: { min: number; max: number };
  categories: string[];
  legal: { consentTextVersion: string; privacyUrl: string; disclosureUrl: string };
};

export type SurveySession = {
  sessionToken: string;
  expiresAtUtc: string;
};

export type FeedbackSubmissionResult = {
  id: string;
  status: FeedbackStatus;
  googleReviewUrl: string | null;
  privateContactUrl: string | null;
  note: string;
};

export type OperationsSummary = {
  generatedAtUtc: string;
  outbox: { pending: number; deadLetters: number; oldestPending: string | null };
  backup: { enabled: boolean; latestBackup: string | null };
  alerts: Array<{ severity: "warning" | "critical"; code: string; message: string }>;
};

export type OutboxPage = {
  page: number;
  pageSize: number;
  total: number;
  items: Array<{
    id: string;
    type: string;
    attemptCount: number;
    createdAtUtc: string;
    processedAtUtc: string | null;
    deadLetteredAtUtc: string | null;
    lastError: string | null;
  }>;
};

export type AuditLogPage = {
  page: number;
  pageSize: number;
  total: number;
  items: Array<{
    id: string;
    tenantId: string;
    tenantName: string;
    businessNames: string[];
    actorName: string | null;
    action: string;
    entityType: string;
    ipAddress: string | null;
    createdAtUtc: string;
  }>;
};

export type TenantUser = {
  id: string;
  userId: string;
  email: string;
  displayName: string;
  role: "TenantOwner" | "Manager" | "Staff" | "Analyst";
  allLocations: boolean;
  isActive: boolean;
  locationIds: string[];
  createdAtUtc: string;
};

export type PlatformTenant = {
  id: string;
  name: string;
  slug: string;
  isActive: boolean;
  createdAtUtc: string;
  plan: "Starter" | "Growth" | "Scale";
  status: "Trialing" | "Active" | "PastDue" | "Canceled";
  periodEndUtc: string;
};
export type OwnerOnboarding = {
  recipient: string;
  onboardingUrl: string | null;
};
export type TenantUsage = {
  plan: string;
  status: string;
  periodStartUtc: string;
  periodEndUtc: string;
  users: { used: number; limit: number };
  locations: { used: number; limit: number };
  touchpoints: { used: number; limit: number };
  monthlyFeedback: { used: number; limit: number; overage: number };
};
export type SupportDiagnostics = {
  tenantId: string;
  pendingOutbox: number;
  deadLetterOutbox: number;
  lastFeedbackUtc: string | null;
  lastAuditUtc: string | null;
  note: string;
};
