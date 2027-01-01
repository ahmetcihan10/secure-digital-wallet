import axios from 'axios';
import type { ParsedApiError, ProblemDetails } from '../types/api';

function normalizeFieldErrors(errors?: Record<string, string[]>): Record<string, string[]> {
  if (!errors || typeof errors !== 'object') {
    return {};
  }

  const normalized: Record<string, string[]> = {};
  for (const [key, messages] of Object.entries(errors)) {
    if (Array.isArray(messages) && messages.length > 0) {
      normalized[key.toLowerCase()] = messages;
    }
  }
  return normalized;
}

export function getFieldError(error: ParsedApiError | null, fieldName: string): string | undefined {
  if (!error) {
    return undefined;
  }
  const messages = error.fieldErrors[fieldName.toLowerCase()];
  return messages?.[0];
}

export function parseApiError(error: unknown): ParsedApiError {
  if (axios.isAxiosError(error)) {
    if (!error.response) {
      return {
        title: 'Bağlantı Hatası',
        message: 'Sunucuya ulaşılamıyor. Backend servisinin (http://localhost:5207) çalıştığından emin olun.',
        fieldErrors: {},
      };
    }

    const status = error.response.status;
    const data = error.response.data as ProblemDetails | undefined;
    const fieldErrors = normalizeFieldErrors(data?.errors);
    const retryAfterHeader = error.response.headers?.['retry-after'];
    const retryAfterSeconds = retryAfterHeader ? Number.parseInt(String(retryAfterHeader), 10) : undefined;
    const correlationId =
      data?.correlationId ??
      (typeof error.response.headers?.['x-correlation-id'] === 'string'
        ? error.response.headers['x-correlation-id']
        : undefined);

    if (status === 429) {
      const waitInfo =
        retryAfterSeconds && !Number.isNaN(retryAfterSeconds)
          ? ` Lütfen ${retryAfterSeconds} saniye sonra tekrar deneyin.`
          : ' Lütfen kısa bir süre sonra tekrar deneyin.';
      return {
        status,
        title: data?.title ?? 'Çok Fazla İstek',
        message: data?.detail ?? `İstek hız sınırını aştınız.${waitInfo}`,
        correlationId,
        retryAfterSeconds: Number.isNaN(retryAfterSeconds ?? NaN) ? undefined : retryAfterSeconds,
        fieldErrors,
      };
    }

    return {
      status,
      title: data?.title ?? 'İşlem Başarısız',
      message: data?.detail ?? 'İstek işlenirken bir hata oluştu.',
      correlationId,
      fieldErrors,
    };
  }

  return {
    title: 'Beklenmeyen Hata',
    message: error instanceof Error ? error.message : 'Bilinmeyen bir hata oluştu.',
    fieldErrors: {},
  };
}
