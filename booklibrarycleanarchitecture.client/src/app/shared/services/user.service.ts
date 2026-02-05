import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { map, Observable } from 'rxjs';
import { User } from 'src/app/_interfaces/user/user';
import { environment } from 'src/environments/environment';

@Injectable({
  providedIn: 'root'
})
export class UserService {

  baseApiUrl : string = environment.serviceUrl;

constructor(private http: HttpClient)
{
 }

getUserRoles(token:string|null): Observable<string[]> {
  const headers = new HttpHeaders({
    'Content-Type': 'application/json',
    Authorization: `Bearer ${token}`,
  });
  return this.http.get<string[]>(this.baseApiUrl + 'Users/user-roles', {headers});
}

getUsersAsync():Observable<User[]> {

  return this.http.get(`${environment.serviceUrl}/Users/getUsersAsync`).pipe(
    map((response: any) => {
      console.log(response);
      return response;

    }));
}

loadUsersWithAdditionalInfo(){
  return this.http.get(`${environment.serviceUrl}/Users/getUsersWithInfoAsync`).pipe(
    map((response:any) => {
      console.log(response);
      return response;
    }));
}

deactivateUser(id:string):Observable<boolean> {
    return this.http.patch(`${environment.serviceUrl}/Users/deactivateUserAsync/${id}`, null).pipe(
      map((response:any) => {
        console.log(response);
        return response;
      })
    );
}
}
