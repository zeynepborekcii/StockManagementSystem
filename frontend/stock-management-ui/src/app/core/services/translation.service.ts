import { HttpClient } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { PrimeNG } from 'primeng/config';
import { firstValueFrom } from 'rxjs';

export type AppLanguage = 'tr' | 'en';

interface TranslationDictionary {
  [key: string]: string | TranslationDictionary;
}

@Injectable({
  providedIn: 'root'
})
export class TranslationService {
  private readonly httpClient = inject(HttpClient);
  private readonly primeNg = inject(PrimeNG);
  private readonly storageKey = 'stock-management-ui.language';
  private readonly defaultLanguage: AppLanguage = 'tr';
  private readonly dictionaries = new Map<AppLanguage, TranslationDictionary>();
  private readonly currentLanguageSignal = signal<AppLanguage>(this.defaultLanguage);
  private readonly currentDictionarySignal = signal<TranslationDictionary>({});

  readonly currentLanguage = computed(() => this.currentLanguageSignal());
  readonly currentLocale = computed(() => (this.currentLanguageSignal() === 'tr' ? 'tr-TR' : 'en-US'));
  readonly availableLanguages: AppLanguage[] = ['tr', 'en'];

  async initialize(): Promise<void> {
    await this.setLanguage(this.getStoredLanguage());
  }

  async setLanguage(language: AppLanguage): Promise<void> {
    const nextLanguage = this.isSupportedLanguage(language) ? language : this.defaultLanguage;
    const dictionary = await this.loadDictionary(nextLanguage);

    this.currentLanguageSignal.set(nextLanguage);
    this.currentDictionarySignal.set(dictionary);
    this.applyPrimeNgTranslations();
    localStorage.setItem(this.storageKey, nextLanguage);
  }

  translate(key: string, params?: Record<string, string | number>): string {
    const rawValue = this.resolve(this.currentDictionarySignal(), key);

    if (!rawValue) {
      return key;
    }

    if (!params) {
      return rawValue;
    }

    return Object.entries(params).reduce(
      (value, [paramKey, paramValue]) => value.replaceAll(`{{${paramKey}}}`, String(paramValue)),
      rawValue
    );
  }

  private async loadDictionary(language: AppLanguage): Promise<TranslationDictionary> {
    const cachedDictionary = this.dictionaries.get(language);

    if (cachedDictionary) {
      return cachedDictionary;
    }

    const dictionary = await firstValueFrom(
      this.httpClient.get<TranslationDictionary>(`assets/i18n/${language}.json`)
    );

    this.dictionaries.set(language, dictionary);
    return dictionary;
  }

  private getStoredLanguage(): AppLanguage {
    const storedLanguage = localStorage.getItem(this.storageKey);
    return this.isSupportedLanguage(storedLanguage) ? storedLanguage : this.defaultLanguage;
  }

  private isSupportedLanguage(value: string | null): value is AppLanguage {
    return value === 'tr' || value === 'en';
  }

  private resolve(dictionary: TranslationDictionary, key: string): string | null {
    const segments = key.split('.');
    let currentValue: string | TranslationDictionary | undefined = dictionary;

    for (const segment of segments) {
      if (!currentValue || typeof currentValue === 'string') {
        return null;
      }

      currentValue = currentValue[segment];
    }

    return typeof currentValue === 'string' ? currentValue : null;
  }

  private applyPrimeNgTranslations(): void {
    this.primeNg.setTranslation({
      emptyMessage: this.translate('common.primeng.emptyMessage'),
      emptyFilterMessage: this.translate('common.primeng.emptyFilterMessage'),
      searchMessage: this.translate('common.primeng.searchMessage'),
      selectionMessage: this.translate('common.primeng.selectionMessage'),
      emptySearchMessage: this.translate('common.primeng.emptySearchMessage'),
      emptySelectionMessage: this.translate('common.primeng.emptySelectionMessage')
    });
  }
}
