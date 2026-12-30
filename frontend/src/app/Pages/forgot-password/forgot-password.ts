import { Component, inject, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';

@Component({
  selector: 'app-forgot-password',
  imports: [ReactiveFormsModule, RouterLink],
  styleUrl: '../register/register.css',
  template: `
    <main class="page"><section class="card">
      <h1>Forgot password<span>?</span></h1>
      @if (sent()) {
        <p class="sub">If this email is registered, a reset link is on its way.</p>
      } @else {
        <label>Email <input type="email" [formControl]="email"></label>
        @if (email.touched && email.invalid) { <small>Enter a valid email.</small> }
        @if (error()) { <small role="alert">{{ error() }}</small> }
        <button class="btn" (click)="submit()" [disabled]="loading()">Send reset link</button>
      }
      <p class="sub"><a routerLink="/login">Back to sign in</a></p>
    </section></main>
  `,
})
export class ForgotPassword {
  private readonly auth = inject(AuthService);
  readonly email = new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.email] });
  readonly loading = signal(false);
  readonly sent = signal(false);
  readonly error = signal('');

  submit(): void {
    this.email.markAsTouched();
    if (this.email.invalid) return;
    this.loading.set(true);
    this.error.set('');
    this.auth.forgotPassword(this.email.value).subscribe({
      next: () => this.sent.set(true),
      error: () => {
        this.loading.set(false);
        this.error.set('Something went wrong. Please try again.');
      },
    });
  }
}