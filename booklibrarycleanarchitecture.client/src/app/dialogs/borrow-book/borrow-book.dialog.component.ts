import { Component, Inject, OnInit } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatSnackBar } from '@angular/material/snack-bar';
import { Book } from 'src/app/_interfaces/book';
import { User } from 'src/app/_interfaces/user/user';
import { BookService } from 'src/app/shared/services/book.service';
import { UserService } from 'src/app/shared/services/user.service';

@Component({
  selector: 'app-borrow-book',
  standalone: false,
  templateUrl: './borrow-book.dialog.component.html',
  styleUrls: ['./borrow-book.dialog.component.css']
})
export class BorrowBookDialogComponent implements OnInit {
  selectedUsers: User[];
  selectedUser:string;
  selected: string;

  constructor(public dialogRef: MatDialogRef<BorrowBookDialogComponent>,
    @Inject(MAT_DIALOG_DATA) public data: Book,
    public bookService: BookService, public userService:UserService,
    private snackBar: MatSnackBar) { }

    ngOnInit(){
      this.selectedUser = 'no-option';
      this.userService.getUsersAsync().subscribe(data => {
          this.selectedUsers = data;
      });
    }

  submit() {

    // empty stuff
  }

  confirmBorrow(selectedUser:string) {
    this.bookService.borrowBook(this.data.id, this.selectedUser).subscribe({
      next: data => {
        this.snackBar.open("Successfully borrowed", "Okay!", {duration: 3000});
        this.dialogRef.close(1);
    },
    error:err => {
      this.snackBar.open('Error occurred. Details: ' + err.name + ' ' + err.error, "Okay!", {duration: 8000});
      this.dialogRef.close(0);
    }
   });
  }

}

