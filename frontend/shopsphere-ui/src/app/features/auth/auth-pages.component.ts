import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterModule } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { NotificationService } from '../../core/services/notification.service';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterModule],
  template: `
    <div class="auth-wrap">
      <div class="auth-card ss-card">
        <a routerLink="/" class="brand"><span class="dot">S</span> ShopSphere</a>
        <h1>Welcome back</h1>
        <p class="sub">Sign in to your account to continue shopping or manage operations.</p>

        <form [formGroup]="form" (ngSubmit)="submit()" class="d-flex flex-column gap-3">
          <div>
            <label class="ss-label">Email address</label>
            <input class="ss-input" type="email" formControlName="email" placeholder="you@example.com" />
          </div>
          <div>
            <label class="ss-label">Password</label>
            <input class="ss-input" type="password" formControlName="password" placeholder="••••••••" />
          </div>
          <div class="d-flex justify-content-end">
            <a routerLink="/auth/forgot-password" class="link-sm">Forgot password?</a>
          </div>
          <button class="ss-btn ss-btn-primary w-100" [disabled]="form.invalid || submitting">
            {{ submitting ? 'Signing in...' : 'Sign in' }}
          </button>
        </form>

        <p class="foot">New to ShopSphere? <a routerLink="/auth/register" class="link-sm">Create an account</a></p>
      </div>
    </div>
  `,
  styles: [`
    .auth-wrap { min-height: 100vh; display: flex; align-items: center; justify-content: center; padding: 24px; background: linear-gradient(135deg, #eef2ff 0%, #f8fafc 60%, #e0f2fe 100%); }
    .auth-card { width: 100%; max-width: 430px; padding: 36px; }
    .brand { display: inline-flex; align-items: center; gap: 8px; font-weight: 800; font-size: 1.15rem; margin-bottom: 18px; }
    .dot { width: 28px; height: 28px; border-radius: 7px; background: var(--ss-primary); color: #fff; display: inline-flex; align-items: center; justify-content: center; }
    h1 { margin: 0 0 6px; font-size: 1.5rem; font-weight: 800; }
    .sub { color: var(--ss-muted); font-size: 0.9rem; margin: 0 0 22px; }
    .link-sm { color: var(--ss-primary); font-size: 0.85rem; font-weight: 600; }
    .foot { text-align: center; font-size: 0.875rem; color: var(--ss-muted); margin: 20px 0 0; }
  `]
})
export class LoginComponent {
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly notify = inject(NotificationService);
  submitting = false;

  form = this.fb.nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required]]
  });

  submit(): void {
    if (this.form.invalid) return;
    this.submitting = true;
    this.auth.login(this.form.getRawValue()).subscribe({
      next: () => {
        this.notify.success('Signed in successfully!');
        const returnUrl = this.route.snapshot.queryParamMap.get('returnUrl') || '/';
        this.router.navigateByUrl(returnUrl);
      },
      error: () => { this.submitting = false; }
    });
  }
}

@Component({
  selector: 'app-register',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterModule],
  template: `
    <div class="auth-wrap">
      <div class="auth-card ss-card">
        <a routerLink="/" class="brand"><span class="dot">S</span> ShopSphere</a>
        <h1>Create your account</h1>
        <p class="sub">Join ShopSphere for fast checkout, order tracking, and exclusive offers.</p>

        <form [formGroup]="form" (ngSubmit)="submit()" class="d-flex flex-column gap-3">
          <div class="row g-2">
            <div class="col-6">
              <label class="ss-label">First name</label>
              <input class="ss-input" formControlName="firstName" />
            </div>
            <div class="col-6">
              <label class="ss-label">Last name</label>
              <input class="ss-input" formControlName="lastName" />
            </div>
          </div>
          <div>
            <label class="ss-label">Email address</label>
            <input class="ss-input" type="email" formControlName="email" />
          </div>
          <div>
            <label class="ss-label">Phone number</label>
            <input class="ss-input" formControlName="phoneNumber" placeholder="+91-9800000000" />
          </div>
          <div>
            <label class="ss-label">Password</label>
            <input class="ss-input" type="password" formControlName="password" placeholder="Min 8 chars, A-z, 0-9, symbol" />
            @if (form.controls.password.touched && form.controls.password.invalid) {
              <div class="ss-error-text">Use at least 8 characters with uppercase, lowercase, digit, and special character.</div>
            }
          </div>
          <button class="ss-btn ss-btn-primary w-100" [disabled]="form.invalid || submitting">
            {{ submitting ? 'Creating account...' : 'Create account' }}
          </button>
        </form>
        <p class="foot">Already have an account? <a routerLink="/auth/login" class="link-sm">Sign in</a></p>
      </div>
    </div>
  `,
  styles: [`
    .auth-wrap { min-height: 100vh; display: flex; align-items: center; justify-content: center; padding: 24px; background: linear-gradient(135deg, #eef2ff 0%, #f8fafc 60%, #e0f2fe 100%); }
    .auth-card { width: 100%; max-width: 460px; padding: 36px; }
    .brand { display: inline-flex; align-items: center; gap: 8px; font-weight: 800; font-size: 1.15rem; margin-bottom: 18px; }
    .dot { width: 28px; height: 28px; border-radius: 7px; background: var(--ss-primary); color: #fff; display: inline-flex; align-items: center; justify-content: center; }
    h1 { margin: 0 0 6px; font-size: 1.5rem; font-weight: 800; }
    .sub { color: var(--ss-muted); font-size: 0.9rem; margin: 0 0 22px; }
    .link-sm { color: var(--ss-primary); font-size: 0.85rem; font-weight: 600; }
    .foot { text-align: center; font-size: 0.875rem; color: var(--ss-muted); margin: 20px 0 0; }
  `]
})
export class RegisterComponent {
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly notify = inject(NotificationService);
  submitting = false;

  form = this.fb.nonNullable.group({
    firstName: ['', [Validators.required]],
    lastName: ['', [Validators.required]],
    email: ['', [Validators.required, Validators.email]],
    phoneNumber: [''],
    password: ['', [Validators.required, Validators.minLength(8), Validators.pattern(/^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^a-zA-Z0-9]).+$/)]]
  });

  submit(): void {
    if (this.form.invalid) return;
    this.submitting = true;
    this.auth.register(this.form.getRawValue()).subscribe({
      next: () => {
        this.notify.success('Welcome to ShopSphere!');
        this.router.navigate(['/']);
      },
      error: () => { this.submitting = false; }
    });
  }
}

@Component({
  selector: 'app-forgot-password',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterModule],
  template: `
    <div class="auth-wrap">
      <div class="auth-card ss-card">
        <a routerLink="/" class="brand"><span class="dot">S</span> ShopSphere</a>
        <h1>Reset password</h1>
        <p class="sub">{{ step === 1 ? 'Enter your email to receive a reset token.' : 'Enter the token and choose a new password.' }}</p>

        @if (step === 1) {
          <form [formGroup]="requestForm" (ngSubmit)="requestReset()" class="d-flex flex-column gap-3">
            <div>
              <label class="ss-label">Email address</label>
              <input class="ss-input" type="email" formControlName="email" />
            </div>
            <button class="ss-btn ss-btn-primary w-100" [disabled]="requestForm.invalid">Send reset token</button>
          </form>
        } @else {
          <form [formGroup]="resetForm" (ngSubmit)="confirmReset()" class="d-flex flex-column gap-3">
            <div>
              <label class="ss-label">Reset token</label>
              <input class="ss-input" formControlName="token" />
            </div>
            <div>
              <label class="ss-label">New password</label>
              <input class="ss-input" type="password" formControlName="newPassword" />
            </div>
            <button class="ss-btn ss-btn-primary w-100" [disabled]="resetForm.invalid">Update password</button>
          </form>
        }
        <p class="foot"><a routerLink="/auth/login" class="link-sm">← Back to sign in</a></p>
      </div>
    </div>
  `,
  styles: [`
    .auth-wrap { min-height: 100vh; display: flex; align-items: center; justify-content: center; padding: 24px; background: linear-gradient(135deg, #eef2ff 0%, #f8fafc 60%, #e0f2fe 100%); }
    .auth-card { width: 100%; max-width: 430px; padding: 36px; }
    .brand { display: inline-flex; align-items: center; gap: 8px; font-weight: 800; font-size: 1.15rem; margin-bottom: 18px; }
    .dot { width: 28px; height: 28px; border-radius: 7px; background: var(--ss-primary); color: #fff; display: inline-flex; align-items: center; justify-content: center; }
    h1 { margin: 0 0 6px; font-size: 1.5rem; font-weight: 800; }
    .sub { color: var(--ss-muted); font-size: 0.9rem; margin: 0 0 22px; }
    .link-sm { color: var(--ss-primary); font-size: 0.85rem; font-weight: 600; }
    .foot { text-align: center; font-size: 0.875rem; color: var(--ss-muted); margin: 20px 0 0; }
  `]
})
export class ForgotPasswordComponent {
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly notify = inject(NotificationService);
  private readonly router = inject(Router);
  step = 1;

  requestForm = this.fb.nonNullable.group({ email: ['', [Validators.required, Validators.email]] });
  resetForm = this.fb.nonNullable.group({ token: ['', Validators.required], newPassword: ['', [Validators.required, Validators.minLength(8)]] });

  requestReset(): void {
    const email = this.requestForm.getRawValue().email;
    this.auth.forgotPassword(email).subscribe(res => {
      this.notify.info(res.data.message);
      if (res.data.developmentResetToken) {
        this.resetForm.patchValue({ token: res.data.developmentResetToken });
      }
      this.step = 2;
    });
  }

  confirmReset(): void {
    this.auth.resetPassword({
      email: this.requestForm.getRawValue().email,
      ...this.resetForm.getRawValue()
    }).subscribe(() => {
      this.notify.success('Password reset successfully. Please sign in.');
      this.router.navigate(['/auth/login']);
    });
  }
}

