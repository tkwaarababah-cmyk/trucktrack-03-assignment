import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { HttpErrorResponse } from '@angular/common/http';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';

@Component({
  selector: 'app-register',
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './register.html',
  styleUrl: './register.css',
})
export class Register {
  private readonly auth = inject(AuthService);
private readonly router = inject(Router);
  readonly loading = signal(false);
  readonly done = signal(false);
  readonly error = signal('');

  readonly form = inject(FormBuilder).nonNullable.group({
    fullName: ['', [Validators.required, Validators.maxLength(100)]],
    email: ['', [Validators.required, Validators.email, Validators.maxLength(100)]],
    phoneNumber: ['', [Validators.required, Validators.pattern(/^\+?[0-9]{9,15}$/)]],
    password: ['', [Validators.required, Validators.pattern(/^(?=.*[a-z])(?=.*[A-Z])(?=.*[0-9]).{8,}$/)]],
    confirm: ['', Validators.required],
  });

  invalid(name: keyof typeof this.form.controls): boolean {
    const control = this.form.controls[name];
    return control.touched && control.invalid;
  }

  submit(): void {
    this.form.markAllAsTouched();
    const { confirm, ...body } = this.form.getRawValue();
    if (this.form.invalid || confirm !== body.password || this.loading()) return;

    this.loading.set(true);
    this.error.set('');
    this.auth.register({ ...body, confirmPassword: confirm }).subscribe({
       next: () => this.router.navigate(['/login'], { queryParams: { success: 'registered' } }),
      error: (e: HttpErrorResponse) => {
        this.loading.set(false);
        this.error.set(e.status === 409 ? 'This email is already registered.' : 'Something went wrong. Please try again.');
      },
    });
  }
}