import { HttpErrorResponse } from '@angular/common/http';

export interface APIErrorResponse extends HttpErrorResponse {
  error: {
    status: string;
    code?: string;
    title: string;
    detail: string;
  };
}
