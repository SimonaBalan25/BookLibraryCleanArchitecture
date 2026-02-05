import { HttpErrorResponse, HttpEvent, HttpHandler, HttpRequest } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Router } from '@angular/router';
import { MatSnackBar } from '@angular/material/snack-bar';
import { catchError, Observable, throwError } from 'rxjs';
import { APIErrorResponse } from './api-error-response';

@Injectable({
  providedIn: 'root'
})
export class ErrorHandlerService {

  constructor(private router: Router,  private readonly snackBar: MatSnackBar) { }

  intercept(req: HttpRequest<any>, next: HttpHandler): Observable<HttpEvent<any>> {
    return next.handle(req)
    .pipe(
      catchError((error: APIErrorResponse) => {
        const newRequest = req.clone();
        let errorMessage = this.handleError(error);
        this.snackBar.open(errorMessage, 'Close', { duration: 3000 });
        return throwError(() => new Error(errorMessage));
      })
    )
  }

  private handleError = (error: APIErrorResponse) : string => {
    if(error.status === 404) {
      return this.handleNotFound(error);
    }
    else if(error.status === 400) {
      return this.handleBadRequest(error);
    }
    else if(error.status === 401) {
      return this.handleUnauthorized(error);
    }
    else if(error.status === 403) {
      return this.handleForbidden(error);
    }
    else if(error.status === 500) {
      return this.handleInternalServerError(error);
    }
  }

  private handleForbidden = (response: APIErrorResponse) => {
    this.snackBar.open("Forbidden", "Close", { duration: 3000 });
    return "Forbidden";
  }

  private handleNotFound = (response: APIErrorResponse): string => {
    this.snackBar.open("Not Found", "Close", { duration: 3000 });
    return "Not Found";
  }

  private handleBadRequest = (response: APIErrorResponse): string => {
    /* if(this.router.url === '/authentication/register' ||
      this.router.url.startsWith('/authentication/resetpassword')) {
      let message = '';
      const values = Object.values(response.error.title);

      values.map((m: string) => {
         message += m + '<br>';
      })

      return message.slice(0, -4);
    }
    else { */
      return response.error ? response.error.code || response.error.title || 'BadRequest' : 'Bad Request';
    //}
  }

  private handleUnauthorized = (response: APIErrorResponse) => {
    if (this.router.url === '/authentication/login') {
      return 'Unauthorized';
    }
    else {
      this.router.navigate(['/authentication/login'], { queryParams: { returnUrl: this.router.url }});
      return 'Unauthorized access';
    }
  }

  private handleInternalServerError = (response: APIErrorResponse) => {
    return response.error ? response.error.code || response.error.title || 'Internal Server Error' : 'Internal Server Error';
  }
}
