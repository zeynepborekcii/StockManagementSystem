import { inject, Injectable } from '@angular/core';
import { TranslationService } from './translation.service';

interface ApiErrorItem {
  field?: string | null;
  message?: string | null;
}

@Injectable({
  providedIn: 'root'
})
export class ApiErrorService {
  private readonly translationService = inject(TranslationService);

  getMessage(error: unknown): string {
    if (typeof error === 'object' && error !== null && 'error' in error) {
      const errorValue = (error as { error: unknown }).error;

      if (typeof errorValue === 'string') {
        return this.mapMessage(errorValue);
      }

      if (Array.isArray(errorValue)) {
        return errorValue.map((item) => this.mapArrayItem(item)).join(' ');
      }

      if (typeof errorValue === 'object' && errorValue !== null) {
        if ('Errors' in errorValue && Array.isArray((errorValue as { Errors?: unknown }).Errors)) {
          return ((errorValue as { Errors: unknown[] }).Errors as unknown[])
            .map((item) => this.mapArrayItem(item))
            .join(' ');
        }

        if ('Message' in errorValue && typeof (errorValue as { Message?: unknown }).Message === 'string') {
          return this.mapMessage(String((errorValue as { Message: unknown }).Message));
        }

        if ('title' in errorValue) {
          const title = this.mapMessage(String((errorValue as { title: unknown }).title));

          if (title !== String((errorValue as { title: unknown }).title)) {
            return title;
          }
        }

        const fieldMessages = Object.values(errorValue)
          .flatMap((value) => (Array.isArray(value) ? value : [value]))
          .map((value) => this.mapArrayItem(value))
          .filter(Boolean);

        if (fieldMessages.length > 0) {
          return fieldMessages.join(' ');
        }
      }
    }

    return this.translationService.translate('common.messages.tryAgain');
  }

  private mapArrayItem(item: unknown): string {
    if (typeof item === 'string') {
      return this.mapMessage(item);
    }

    if (typeof item === 'object' && item !== null) {
      const errorItem = item as ApiErrorItem;
      return this.mapMessage(errorItem.message ?? this.translationService.translate('common.messages.tryAgain'));
    }

    return this.translationService.translate('common.messages.tryAgain');
  }

  private mapMessage(message: string): string {
    const key = this.knownMessageKeys[message.trim()];
    return key ? this.translationService.translate(key) : message;
  }

  private readonly knownMessageKeys: Record<string, string> = {
    'Please try again.': 'common.messages.tryAgain',
    'One or more validation errors occurred.': 'common.apiErrors.validationError',
    'One or more roles are invalid.': 'common.apiErrors.invalidRoles',
    'A user with the same email already exists.': 'common.apiErrors.duplicateUserEmail',
    'You cannot deactivate your own account.': 'common.apiErrors.cannotDeactivateSelf',
    'User was not found.': 'common.apiErrors.userNotFound',
    'A warehouse with the same name already exists.': 'common.apiErrors.duplicateWarehouseName',
    'A warehouse with the same code already exists.': 'common.apiErrors.duplicateWarehouseCode',
    'Warehouse was not found.': 'common.apiErrors.warehouseNotFound',
    'One or more selected warehouses are invalid.': 'common.apiErrors.invalidSelectedWarehouses',
    'A category with the same name already exists.': 'common.apiErrors.duplicateCategoryName',
    'A product with the same SKU already exists.': 'common.apiErrors.duplicateProductSku',
    'A product with the same barcode already exists.': 'common.apiErrors.duplicateProductBarcode',
    'Product was not found.': 'common.apiErrors.productNotFound',
    'Product image file is required.': 'common.apiErrors.productImageRequired',
    'Product image must be 5 MB or smaller.': 'common.apiErrors.productImageTooLarge',
    'Only JPG, PNG, or WEBP product images are allowed.': 'common.apiErrors.productImageInvalidType',
    'Image URL must start with http:// or https://.': 'common.apiErrors.productImageUrlInvalid',
    'Warehouse stock does not exist for the selected product and warehouse.':
      'common.apiErrors.warehouseStockMissing',
    'Insufficient stock for this warehouse.': 'common.apiErrors.insufficientWarehouseStock',
    'Warehouse assignments cannot be managed for SuperAdmin accounts.':
      'common.apiErrors.superAdminWarehouseAssignmentBlocked',
    'No warehouse assignment was found for your account. Please contact a SuperAdmin.':
      'common.apiErrors.noWarehouseAssignment',
    'At least one active warehouse assignment is required for Admin/User accounts.':
      'common.apiErrors.adminUserWarehouseRequired',
    'SuperAdmin should use direct transfer or approve purchase requests instead of creating purchase requests.':
      'common.apiErrors.superAdminPurchaseCreateBlocked',
    'You do not have access to the selected warehouse.': 'common.apiErrors.warehouseAccessDenied',
    'You do not have access to the source warehouse.': 'common.apiErrors.sourceWarehouseAccessDenied',
    'You do not have access to the target warehouse.': 'common.apiErrors.targetWarehouseAccessDenied',
    'The selected warehouse is inactive.': 'common.apiErrors.inactiveWarehouse',
    'The source warehouse is inactive.': 'common.apiErrors.inactiveSourceWarehouse',
    'The target warehouse is inactive.': 'common.apiErrors.inactiveTargetWarehouse',
    'Passwords must be at least 6 characters.': 'common.apiErrors.passwordTooShort',
    'Passwords must have at least one non alphanumeric character.':
      'common.apiErrors.passwordRequiresNonAlphanumeric',
    'Passwords must have at least one digit (\'0\'-\'9\').': 'common.apiErrors.passwordRequiresDigit',
    'Passwords must have at least one lowercase (\'a\'-\'z\').': 'common.apiErrors.passwordRequiresLower',
    'Passwords must have at least one uppercase (\'A\'-\'Z\').': 'common.apiErrors.passwordRequiresUpper',
    'Passwords must use at least 1 different characters.': 'common.apiErrors.passwordRequiresUniqueChars',
    'Incorrect password.': 'common.apiErrors.incorrectPassword',
    'Email is required.': 'common.apiErrors.emailRequired',
    'Email, token and new password are required.': 'common.apiErrors.resetPasswordRequired',
    'Password reset token is invalid or expired.': 'common.apiErrors.resetPasswordInvalidToken',
    'Avatar file is required.': 'common.apiErrors.avatarRequired',
    'Only JPEG, PNG, WEBP, or GIF images are allowed.': 'common.apiErrors.avatarInvalidType',
    'Avatar image must be 5 MB or smaller.': 'common.apiErrors.avatarTooLarge',
    'You cannot delete your own account.': 'common.apiErrors.cannotDeleteSelf',
    'This user cannot be deleted because related records exist.': 'common.apiErrors.userDeleteBlocked'
  };
}
