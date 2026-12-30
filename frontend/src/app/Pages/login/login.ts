import {
  Component,
  DOCUMENT,
  DestroyRef,
  ElementRef,
  OnDestroy,
  OnInit,
  PLATFORM_ID,
  Renderer2,
  afterNextRender,
  inject,
  signal,
  viewChild,
  
} from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { HttpErrorResponse } from '@angular/common/http';
import { Router, RouterLink,ActivatedRoute } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';
import { GlobeElementKey, GlobeElements, GlobeJourney } from './globe-journey';

type Mode = 'idle' | 'loading' | 'success';

// The success animation (route draw, sweep, progress bar) runs for 1.8s before we redirect
const SUCCESS_DELAY_MS = 1800;

@Component({
  selector: 'app-login',
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './login.html',
  styleUrl: './login.css',
})
export class Login implements OnInit, OnDestroy {
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly renderer = inject(Renderer2);
  private readonly document = inject(DOCUMENT);
  private readonly destroyRef = inject(DestroyRef);
  private readonly isBrowser = isPlatformBrowser(inject(PLATFORM_ID));

  private readonly root = viewChild.required<ElementRef<HTMLElement>>('root');
  private readonly emailInput = viewChild<ElementRef<HTMLInputElement>>('emailInput');
  private readonly pwInput = viewChild<ElementRef<HTMLInputElement>>('pwInput');

  private timers: ReturnType<typeof setTimeout>[] = [];
  private journey: GlobeJourney | null = null;
  private unlistenMove: (() => void) | null = null;

  readonly mode = signal<Mode>('idle');
  readonly shake = signal(false);
  readonly showPw = signal(false);
  readonly errEmail = signal('');
  readonly errPw = signal('');
  readonly formError = signal('');
  private readonly success = inject(ActivatedRoute).snapshot.queryParamMap.get('success');

  readonly form = this.fb.nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required]],
  });
   readonly successMessage =
    this.success === 'registered' ? 'Account created. You can sign in now.'
    : this.success === 'reset' ? 'Password changed. Sign in with your new password.'
    : ''

  constructor() {
    // Browser only (never during SSR/prerender): mouse spotlight + the truck journey on the globe.
    // Plain DOM listeners and requestAnimationFrame - no change detection per frame or per mouse move.
    afterNextRender(() => {
      const root = this.root().nativeElement;
      this.unlistenMove = this.renderer.listen(root, 'mousemove', (e: MouseEvent) =>
        this.onMove(e),
      );
      const els: GlobeElements = {};
      root
        .querySelectorAll<SVGElement>('[data-el]')
        .forEach((el) => (els[el.dataset['el'] as GlobeElementKey] = el));
      this.journey = new GlobeJourney(els, this.reducedMotion());
    });
  }

  // the design sets `body { margin: 0; background: #0A1426 }` - apply it only while this page is shown
  ngOnInit(): void {
    const body = this.document.body;
    this.renderer.setStyle(body, 'margin', '0');
    this.renderer.setStyle(body, 'background', '#0A1426');
  }

  ngOnDestroy(): void {
    this.timers.forEach(clearTimeout);
    this.unlistenMove?.();
    this.journey?.destroy();
    const body = this.document.body;
    this.renderer.removeStyle(body, 'margin');
    this.renderer.removeStyle(body, 'background');
  }

  // mouse spotlight + globe parallax (same maths as the design)
  private onMove(e: MouseEvent): void {
    const el = this.root().nativeElement;
    const r = el.getBoundingClientRect();
    const x = e.clientX - r.left;
    const y = e.clientY - r.top;
    el.style.setProperty('--mx', x + 'px');
    el.style.setProperty('--my', y + 'px');
    el.style.setProperty('--px', (x / r.width - 0.5).toFixed(3));
    el.style.setProperty('--py', (y / r.height - 0.5).toFixed(3));
  }

  clearEmailError(): void {
    this.errEmail.set('');
    this.formError.set('');
  }

  clearPwError(): void {
    this.errPw.set('');
    this.formError.set('');
  }

  submit(): void {
    if (this.mode() !== 'idle') return; // no duplicate submissions

    const { email, password } = this.form.controls;
    const errEmail = email.hasError('required')
      ? 'Enter your email address.'
      : email.hasError('email')
        ? 'Enter a valid email, like name@company.com.'
        : '';
    const errPw = password.hasError('required') ? 'Enter your password.' : '';

    if (errEmail || errPw) {
      this.errEmail.set(errEmail);
      this.errPw.set(errPw);
      this.formError.set('');
      this.focus(errEmail ? this.emailInput() : this.pwInput());
      return;
    }

    this.mode.set('loading');
    this.formError.set('');
    this.shake.set(false);
    const body = this.form.getRawValue();
    this.form.disable();

    this.auth
      .login(body)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.mode.set('success');
          // first login with a temporary password then must change it before anything else
          // Driver has no page yet (FR-15) -> home for now; change it to the driver page when it exists
          const target =  res.mustChangePassword ?
           '/change-password'
            : res.role === 'Driver'
             ? '/my-trips' 
             : '/admin';
          this.later(
            () => this.router.navigateByUrl(target),
            this.reducedMotion() ? 0 : SUCCESS_DELAY_MS,
          );
        },
        error: (err: HttpErrorResponse) => {
          this.form.enable();
          this.mode.set('idle');
          this.formError.set(
            err.status === 401
              ? 'Invalid email or password.'
              : err.status === 0
                ? 'Cannot reach the server. Is the API running?'
                : 'Something went wrong. Please try again.',
          );
          this.shake.set(true);
          this.focus(this.pwInput());
          this.later(() => this.shake.set(false), 500);
        },
      });
  }

  private later(fn: () => void, ms: number): void {
    this.timers.push(setTimeout(fn, ms));
  }

  private focus(ref: ElementRef<HTMLInputElement> | undefined): void {
    if (ref) this.later(() => ref.nativeElement.focus(), 30);
  }

  private reducedMotion(): boolean {
    return this.isBrowser && window.matchMedia('(prefers-reduced-motion: reduce)').matches;
  }
}
