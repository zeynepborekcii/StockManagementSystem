import { CommonModule } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { CardModule } from 'primeng/card';
import { InputTextModule } from 'primeng/inputtext';
import { PasswordModule } from 'primeng/password';
import { TranslatePipe } from '../../../../core/pipes/translate.pipe';
import { AuthService } from '../../../../core/services/auth.service';
import { TranslationService } from '../../../../core/services/translation.service';

@Component({
  selector: 'app-login-page',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterLink, ButtonModule, CardModule, InputTextModule, PasswordModule, TranslatePipe],
  templateUrl: './login-page.component.html',
  styleUrl: './login-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class LoginPageComponent {
  private readonly formBuilder = inject(FormBuilder);
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly translationService = inject(TranslationService);

  private submitIndicatorTimeoutId: number | null = null;

  readonly loginForm = this.formBuilder.nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required]]
  });

  isSubmitting = false;
  isAuthenticating = false;
  errorMessage = '';

  constructor() {
    if (this.authService.isAuthenticated()) {
      void this.router.navigate(['/dashboard']);
    }
  }

  submit(): void {
    if (this.loginForm.invalid || this.isAuthenticating) {
      this.loginForm.markAllAsTouched();
      return;
    }

    this.isAuthenticating = true;
    this.errorMessage = '';
    this.startSubmitIndicatorDelay();

    this.authService
      .login(this.loginForm.getRawValue())
      .pipe(
        finalize(() => {
          this.isAuthenticating = false;
          this.clearSubmitIndicatorDelay();
          this.isSubmitting = false;
        })
      )
      .subscribe({
        next: () => {
          const redirectUrl = this.route.snapshot.queryParamMap.get('redirectUrl') ?? '/dashboard';
          void this.router.navigateByUrl(redirectUrl);
        },
        error: (error: unknown) => {
          if (error instanceof HttpErrorResponse && error.status === 401) {
            this.errorMessage = this.translationService.translate('login.messages.invalidCredentials');
            return;
          }

          if (error instanceof HttpErrorResponse && error.status === 403) {
            this.errorMessage = this.translationService.translate('login.messages.inactiveAccount');
            return;
          }

          this.errorMessage = this.translationService.translate('login.messages.loginFailed');
        }
      });
  }

  private startSubmitIndicatorDelay(): void {
    this.clearSubmitIndicatorDelay();
    this.submitIndicatorTimeoutId = window.setTimeout(() => {
      this.isSubmitting = true;
    }, 180);
  }

  private clearSubmitIndicatorDelay(): void {
    if (this.submitIndicatorTimeoutId === null) {
      return;
    }

    window.clearTimeout(this.submitIndicatorTimeoutId);
    this.submitIndicatorTimeoutId = null;
  }
}
