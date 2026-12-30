import { Component, inject, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';

@Component({
  selector: 'app-reset-password',
  imports: [ReactiveFormsModule, RouterLink],
  styleUrl: '../register/register.css',
  template: `
    <main class="page"><section class="card">
      <h1>New password<span>.</span></h1>
      <label>New password <input type="password" [formControl]="password"></label>
      @if (password.touched && password.invalid) {
        <small>At least 8 characters with uppercase, lowercase and a number.</small>
      }
      <label>Confirm password <input type="password" [formControl]="confirm"></label>
      @if (confirm.touched && confirm.value !== password.value) { <small>Passwords do not match.</small> }
      @if (error()) { <small role="alert">{{ error() }}</small> }
      <button class="btn" (click)="submit()" [disabled]="loading()">
        {{ loading() ? 'Saving...' : 'Change password' }}
      </button>
      <p class="sub"><a routerLink="/login">Back to log in</a></p>
    </section></main>
  `,
})
export class ResetPassword {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly token = inject(ActivatedRoute).snapshot.queryParamMap.get('token') ?? '';
  readonly password = new FormControl('', {
    nonNullable: true,
    validators: [Validators.required, Validators.pattern(/^(?=.*[a-z])(?=.*[A-Z])(?=.*[0-9]).{8,}$/)],
  });
  readonly confirm = new FormControl('', { nonNullable: true });
  readonly loading = signal(false);
  readonly error = signal('');

  submit(): void {
    this.password.markAsTouched();
    this.confirm.markAsTouched();
    if (this.password.invalid || this.confirm.value !== this.password.value) return;
    this.loading.set(true);
    this.error.set('');
    this.auth.resetPassword(this.token, this.password.value, this.confirm.value).subscribe({
      next: () => this.router.navigate(['/login'], { queryParams: { success: 'reset' } }),
      error: () => {
        this.loading.set(false);
        this.error.set('This reset link is invalid or has expired.');
      },
    });
  }
}