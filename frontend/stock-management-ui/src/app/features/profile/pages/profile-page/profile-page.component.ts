import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, OnDestroy, OnInit, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { finalize } from 'rxjs';
import { MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { PasswordModule } from 'primeng/password';
import { TagModule } from 'primeng/tag';
import { ToastModule } from 'primeng/toast';
import { BackButtonComponent } from '../../../../core/components/back-button/back-button.component';
import { ROLE_NAMES } from '../../../../core/constants/roles';
import { CurrentUser } from '../../../../core/models/current-user.model';
import { TranslatePipe } from '../../../../core/pipes/translate.pipe';
import { ApiErrorService } from '../../../../core/services/api-error.service';
import { AuthService } from '../../../../core/services/auth.service';
import { TranslationService } from '../../../../core/services/translation.service';

@Component({
  selector: 'app-profile-page',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, ButtonModule, InputTextModule, PasswordModule, TagModule, ToastModule, BackButtonComponent, TranslatePipe],
  providers: [MessageService],
  templateUrl: './profile-page.component.html',
  styleUrl: './profile-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class ProfilePageComponent implements OnInit, OnDestroy {
  private readonly authService = inject(AuthService);
  private readonly formBuilder = inject(FormBuilder);
  private readonly messageService = inject(MessageService);
  private readonly apiErrorService = inject(ApiErrorService);
  private readonly translationService = inject(TranslationService);

  readonly profile = signal<CurrentUser | null>(this.authService.currentUser());
  readonly isLoading = signal(true);
  readonly isSavingProfile = signal(false);
  readonly isSavingPassword = signal(false);
  readonly isUploadingAvatar = signal(false);
  readonly avatarDisplayUrl = signal<string | null>(this.authService.currentUser()?.avatarUrl ?? null);
  readonly selectedAvatarFileName = signal<string | null>(null);

  readonly profileForm = this.formBuilder.nonNullable.group({
    firstName: ['', [Validators.maxLength(100)]],
    lastName: ['', [Validators.maxLength(100)]],
    email: ['', [Validators.required, Validators.email, Validators.maxLength(256)]],
    avatarUrl: ['', [Validators.maxLength(500)]]
  });

  readonly passwordForm = this.formBuilder.nonNullable.group({
    currentPassword: ['', [Validators.required]],
    newPassword: ['', [Validators.required, Validators.minLength(6)]],
    confirmPassword: ['', [Validators.required]]
  });

  readonly fullName = computed(() => {
    const profile = this.profile();

    if (!profile) {
      return '';
    }

    const fullName = [profile.firstName, profile.lastName].filter(Boolean).join(' ').trim();
    return fullName || profile.email;
  });

  readonly avatarInitials = this.authService.avatarInitials;
  readonly primaryRole = computed(() => this.profile()?.roles[0] ?? ROLE_NAMES.user);
  readonly passwordsMatch = computed(() => this.passwordForm.controls.newPassword.value === this.passwordForm.controls.confirmPassword.value);

  private avatarPreviewObjectUrl: string | null = null;

  ngOnInit(): void {
    this.loadProfile();
  }

  ngOnDestroy(): void {
    this.clearAvatarPreviewObjectUrl();
  }

  loadProfile(): void {
    this.isLoading.set(true);

    this.authService
      .loadCurrentUser()
      .pipe(finalize(() => this.isLoading.set(false)))
      .subscribe({
        next: (profile) => {
          this.profile.set(profile);
          this.avatarDisplayUrl.set(profile.avatarUrl ?? null);
          this.selectedAvatarFileName.set(null);
          this.profileForm.reset({
            firstName: profile.firstName ?? '',
            lastName: profile.lastName ?? '',
            email: profile.email,
            avatarUrl: profile.avatarUrl ?? ''
          });
        },
        error: (error) => {
          this.messageService.add({
            severity: 'error',
            summary: this.translationService.translate('profile.messages.loadError'),
            detail: this.normalizeError(error)
          });
        }
      });
  }

  saveProfile(): void {
    if (this.profileForm.invalid) {
      this.profileForm.markAllAsTouched();
      return;
    }

    const rawValue = this.profileForm.getRawValue();

    this.isSavingProfile.set(true);

    this.authService
      .updateProfile({
        firstName: this.nullIfEmpty(rawValue.firstName),
        lastName: this.nullIfEmpty(rawValue.lastName),
        email: rawValue.email.trim(),
        avatarUrl: this.nullIfEmpty(rawValue.avatarUrl)
      })
      .pipe(finalize(() => this.isSavingProfile.set(false)))
      .subscribe({
        next: (profile) => {
          this.profile.set(profile);
          this.avatarDisplayUrl.set(profile.avatarUrl ?? null);
          this.messageService.add({
            severity: 'success',
            summary: this.translationService.translate('profile.messages.profileUpdatedTitle'),
            detail: this.translationService.translate('profile.messages.profileUpdatedDetail')
          });
        },
        error: (error) => {
          this.messageService.add({
            severity: 'error',
            summary: this.translationService.translate('profile.messages.profileUpdateError'),
            detail: this.normalizeError(error)
          });
        }
      });
  }

  changePassword(): void {
    if (this.passwordForm.invalid || this.shouldShowPasswordMismatch()) {
      this.passwordForm.markAllAsTouched();
      return;
    }

    const rawValue = this.passwordForm.getRawValue();

    this.isSavingPassword.set(true);

    this.authService
      .changePassword({
        currentPassword: rawValue.currentPassword,
        newPassword: rawValue.newPassword
      })
      .pipe(finalize(() => this.isSavingPassword.set(false)))
      .subscribe({
        next: () => {
          this.passwordForm.reset({
            currentPassword: '',
            newPassword: '',
            confirmPassword: ''
          });
          this.messageService.add({
            severity: 'success',
            summary: this.translationService.translate('profile.messages.passwordUpdatedTitle'),
            detail: this.translationService.translate('profile.messages.passwordUpdatedDetail')
          });
        },
        error: (error) => {
          this.messageService.add({
            severity: 'error',
            summary: this.translationService.translate('profile.messages.passwordUpdateError'),
            detail: this.normalizeError(error)
          });
        }
      });
  }

  getRoleSeverity(role: string): 'contrast' | 'info' | 'secondary' {
    if (role === ROLE_NAMES.superAdmin) {
      return 'contrast';
    }

    if (role === ROLE_NAMES.admin) {
      return 'info';
    }

    return 'secondary';
  }

  onAvatarUrlInput(): void {
    if (this.avatarPreviewObjectUrl) {
      return;
    }

    const avatarUrl = this.profileForm.controls.avatarUrl.value.trim();
    this.avatarDisplayUrl.set(avatarUrl || null);
  }

  onAvatarFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];

    if (!file) {
      return;
    }

    if (!file.type.startsWith('image/')) {
      this.messageService.add({
        severity: 'error',
        summary: this.translationService.translate('profile.messages.avatarUploadError'),
        detail: this.translationService.translate('profile.messages.avatarInvalidType')
      });
      input.value = '';
      return;
    }

    this.selectedAvatarFileName.set(file.name);
    this.setAvatarPreview(file);
    this.isUploadingAvatar.set(true);

    this.authService
      .uploadAvatar(file)
      .pipe(finalize(() => this.isUploadingAvatar.set(false)))
      .subscribe({
        next: (profile) => {
          this.clearAvatarPreviewObjectUrl();
          this.profile.set(profile);
          this.avatarDisplayUrl.set(profile.avatarUrl ?? null);
          this.profileForm.patchValue({ avatarUrl: profile.avatarUrl ?? '' });
          this.messageService.add({
            severity: 'success',
            summary: this.translationService.translate('profile.messages.avatarUploadedTitle'),
            detail: this.translationService.translate('profile.messages.avatarUploadedDetail')
          });
        },
        error: (error) => {
          this.clearAvatarPreviewObjectUrl();
          this.avatarDisplayUrl.set(this.profileForm.controls.avatarUrl.value.trim() || this.profile()?.avatarUrl || null);
          this.messageService.add({
            severity: 'error',
            summary: this.translationService.translate('profile.messages.avatarUploadError'),
            detail: this.normalizeError(error)
          });
        }
      });

    input.value = '';
  }

  shouldShowPasswordMismatch(): boolean {
    const { newPassword, confirmPassword } = this.passwordForm.controls;
    return (
      newPassword.value.length > 0 &&
      confirmPassword.value.length > 0 &&
      newPassword.value !== confirmPassword.value
    );
  }

  private nullIfEmpty(value: string): string | null {
    const trimmedValue = value.trim();
    return trimmedValue.length > 0 ? trimmedValue : null;
  }

  private normalizeError(error: unknown): string {
    return this.apiErrorService.getMessage(error);
  }

  private setAvatarPreview(file: File): void {
    this.clearAvatarPreviewObjectUrl();
    this.avatarPreviewObjectUrl = URL.createObjectURL(file);
    this.avatarDisplayUrl.set(this.avatarPreviewObjectUrl);
  }

  private clearAvatarPreviewObjectUrl(): void {
    if (!this.avatarPreviewObjectUrl) {
      return;
    }

    URL.revokeObjectURL(this.avatarPreviewObjectUrl);
    this.avatarPreviewObjectUrl = null;
  }
}
