const API_BASE = "http://localhost:5029";

export type ExtractionResult = {
  id: string;
  fileName: string;
  docType: string;
  status: string;
  reviewRequired: boolean;
  confidence: number;
  // eslint-disable-next-line @typescript-eslint/no-explicit-any
  fields: Record<string, any>;
  fieldConfidence: Record<string, number>;
  provider: string;
  durationMs: number;
  errorMessage?: string | null;
  extractedAt: string;
};

export type DashboardStats = {
  totalExtractions: number;
  plateCount: number;
  mulkiyaCount: number;
  genericDocCount: number;
  avgConfidence: number;
  reviewPending: number;
  recent: Array<{
    id: string;
    fileName: string;
    docType: string;
    status: string;
    reviewRequired: boolean;
    confidence: number;
    durationMs: number;
    createdAt: string;
  }>;
};

export async function uploadFiles(files: File[]): Promise<{ batchId: string; count: number; results: ExtractionResult[] }> {
  const form = new FormData();
  files.forEach((f) => form.append("files", f));
  const r = await fetch(`${API_BASE}/api/extract`, { method: "POST", body: form });
  if (!r.ok) throw new Error(`Upload failed: ${r.status} ${await r.text()}`);
  return r.json();
}

export async function getStats(): Promise<DashboardStats> {
  const r = await fetch(`${API_BASE}/api/dashboard/stats`);  
  if (!r.ok) throw new Error("stats failed");
  return r.json();
}

// eslint-disable-next-line @typescript-eslint/no-explicit-any
export async function patchExtraction(id: string, fields: Record<string, any>, reason = "manual correction") {
  const r = await fetch(`${API_BASE}/api/extract/${id}`, {
    method: "PATCH",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ fields, reason }),
  });
  if (!r.ok) throw new Error("patch failed");
  return r.json();
}
export async function getExtraction(id: string): Promise<ExtractionResult> {
  const r = await fetch(`${API_BASE}/api/extract/${encodeURIComponent(id)}`);

  if (!r.ok) {
    throw new Error("Failed to load extraction history");
  }

  return r.json();
}