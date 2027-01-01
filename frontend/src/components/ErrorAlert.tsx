import { AlertCircle } from 'lucide-react';
import type { ParsedApiError } from '../types/api';

interface ErrorAlertProps {
  error: ParsedApiError | null;
}

export function ErrorAlert({ error }: ErrorAlertProps) {
  if (!error) {
    return null;
  }

  return (
    <div
      role="alert"
      className="rounded-lg border border-red-500/40 bg-red-950/60 px-4 py-3 text-sm text-red-200"
    >
      <div className="flex items-start gap-2.5">
        <AlertCircle className="mt-0.5 h-4 w-4 shrink-0 text-red-400" />
        <div className="min-w-0 flex-1 space-y-1">
          <p className="font-medium text-red-100">{error.title}</p>
          <p className="text-red-200/90">{error.message}</p>
          {error.correlationId && (
            <p className="font-mono text-xs text-red-300/75">
              Correlation ID: {error.correlationId}
            </p>
          )}
        </div>
      </div>
    </div>
  );
}
