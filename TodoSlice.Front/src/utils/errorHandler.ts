import axios from 'axios';
import type { ProblemDetails } from '@/types/api';

export interface ParsedApiError {
  message: string;
  errorCode?: string;
  status?: number;
  validationErrors: string[];
}

export function parseApiError(error: unknown, fallback = 'Ocurrió un error inesperado.'): ParsedApiError {
  if (axios.isAxiosError<ProblemDetails>(error)) {
    const status = error.response?.status;
    const data = error.response?.data;

    if (!error.response) {
      return {
        message: 'No se pudo conectar con el servidor. Verifica que la API esté en ejecución.',
        validationErrors: [],
      };
    }

    const validationErrors: string[] = [];
    if (data?.errors && typeof data.errors === 'object') {
      for (const messages of Object.values(data.errors)) {
        if (Array.isArray(messages)) {
          validationErrors.push(...messages);
        }
      }
    }

    const message =
      validationErrors[0] ||
      data?.detail ||
      data?.title ||
      fallback;

    return {
      message,
      errorCode: data?.errorCode,
      status,
      validationErrors,
    };
  }

  if (error instanceof Error) {
    return {
      message: error.message || fallback,
      validationErrors: [],
    };
  }

  return {
    message: fallback,
    validationErrors: [],
  };
}
