import { Pipe, PipeTransform, inject } from '@angular/core';
import { formatDate } from '@angular/common';
import { TranslationService } from '../services/translation.service';

@Pipe({
  name: 'localizedDate',
  standalone: true,
  pure: false
})
export class LocalizedDatePipe implements PipeTransform {
  private readonly translationService = inject(TranslationService);
  private readonly defaultTimezone = '+0300';

  transform(
    value: string | number | Date | null | undefined,
    format = 'mediumDate',
    timezone?: string
  ): string | null {
    if (value === null || value === undefined || value === '') {
      return null;
    }

    return formatDate(
      this.normalizeUtcValue(value),
      format,
      this.translationService.currentLocale(),
      timezone ?? this.defaultTimezone
    );
  }

  private normalizeUtcValue(value: string | number | Date): string | number | Date {
    if (typeof value !== 'string') {
      return value;
    }

    const trimmedValue = value.trim();
    const hasTime = trimmedValue.includes('T') || trimmedValue.includes(' ');
    const hasTimezone = /(?:Z|[+-]\d{2}:?\d{2})$/i.test(trimmedValue);

    return hasTime && !hasTimezone ? `${trimmedValue}Z` : trimmedValue;
  }
}
