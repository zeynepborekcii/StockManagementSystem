import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { finalize } from 'rxjs';
import { ConfirmationService, MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { DialogModule } from 'primeng/dialog';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { Table, TableModule } from 'primeng/table';
import { TagModule } from 'primeng/tag';
import { ToastModule } from 'primeng/toast';
import { TooltipModule } from 'primeng/tooltip';
import { BackButtonComponent } from '../../../../core/components/back-button/back-button.component';
import { TranslatePipe } from '../../../../core/pipes/translate.pipe';
import { ApiErrorService } from '../../../../core/services/api-error.service';
import { TranslationService } from '../../../../core/services/translation.service';
import { CategoryFormDialogComponent } from '../../components/category-form-dialog/category-form-dialog.component';
import { Category } from '../../models/category.model';
import { CategoryUpsert } from '../../models/category-upsert.model';
import { CategoriesApiService } from '../../services/categories-api.service';

type CategoryStatusFilter = 'all' | 'active' | 'inactive';

@Component({
  selector: 'app-categories-page',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    TableModule,
    ButtonModule,
    ConfirmDialogModule,
    DialogModule,
    IconFieldModule,
    InputIconModule,
    InputTextModule,
    SelectModule,
    TagModule,
    ToastModule,
    TooltipModule,
    BackButtonComponent,
    TranslatePipe,
    CategoryFormDialogComponent
  ],
  providers: [MessageService, ConfirmationService],
  templateUrl: './categories-page.component.html',
  styleUrl: './categories-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class CategoriesPageComponent implements OnInit {
  private readonly categoriesApiService = inject(CategoriesApiService);
  private readonly messageService = inject(MessageService);
  private readonly confirmationService = inject(ConfirmationService);
  private readonly apiErrorService = inject(ApiErrorService);
  private readonly translationService = inject(TranslationService);

  readonly categories = signal<Category[]>([]);
  readonly isLoading = signal(true);
  readonly isSaving = signal(false);
  readonly searchTerm = signal('');
  readonly statusFilter = signal<CategoryStatusFilter>('all');
  readonly isFormVisible = signal(false);
  readonly selectedCategory = signal<Category | null>(null);
  readonly detailsCategory = signal<Category | null>(null);

  readonly categoriesView = computed(() =>
    this.categories()
      .filter((category) => {
        const statusFilter = this.statusFilter();

        if (statusFilter === 'active') {
          return category.isActive;
        }

        if (statusFilter === 'inactive') {
          return !category.isActive;
        }

        return true;
      })
      .sort((first, second) => first.name.localeCompare(second.name))
  );

  readonly activeCategoryCount = computed(() => this.categories().filter((category) => category.isActive).length);
  readonly passiveCategoryCount = computed(() => this.categories().filter((category) => !category.isActive).length);
  readonly filteredCategoryCount = computed(() => this.categoriesView().length);

  readonly statusOptions = computed(() => [
    { label: this.translationService.translate('categories.filters.allStatuses'), value: 'all' as CategoryStatusFilter },
    { label: this.translationService.translate('common.status.active'), value: 'active' as CategoryStatusFilter },
    { label: this.translationService.translate('common.status.inactive'), value: 'inactive' as CategoryStatusFilter }
  ]);

  readonly pageReportTemplate = computed(() =>
    this.translationService.translate('categories.table.pageReport', {
      first: '{first}',
      last: '{last}',
      totalRecords: '{totalRecords}'
    })
  );

  ngOnInit(): void {
    this.loadData();
  }

  loadData(): void {
    this.isLoading.set(true);

    this.categoriesApiService
      .getCategories()
      .pipe(finalize(() => this.isLoading.set(false)))
      .subscribe({
        next: (categories) => this.categories.set(categories),
        error: (error) => {
          this.showError(this.translationService.translate('categories.messages.loadError'), error);
        }
      });
  }

  applyGlobalFilter(table: Table, event: Event): void {
    const value = (event.target as HTMLInputElement).value;
    this.searchTerm.set(value);
    table.filterGlobal(value, 'contains');
  }

  clearFilters(table: Table): void {
    this.searchTerm.set('');
    this.statusFilter.set('all');
    table.clear();
  }

  openCreateDialog(): void {
    this.selectedCategory.set(null);
    this.isFormVisible.set(true);
  }

  openEditDialog(category: Category): void {
    this.selectedCategory.set(category);
    this.isFormVisible.set(true);
  }

  closeFormDialog(): void {
    this.isFormVisible.set(false);
    this.selectedCategory.set(null);
  }

  openDetails(category: Category): void {
    this.detailsCategory.set(category);
  }

  closeDetails(): void {
    this.detailsCategory.set(null);
  }

  saveCategory(request: CategoryUpsert): void {
    const currentCategory = this.selectedCategory();
    const saveRequest = currentCategory
      ? this.categoriesApiService.updateCategory(currentCategory.id, request)
      : this.categoriesApiService.createCategory(request);

    this.isSaving.set(true);

    saveRequest
      .pipe(finalize(() => this.isSaving.set(false)))
      .subscribe({
        next: (savedCategory) => {
          this.upsertCategory(savedCategory);
          this.closeFormDialog();
          this.messageService.add({
            severity: 'success',
            summary: this.translationService.translate(
              currentCategory ? 'categories.messages.updatedTitle' : 'categories.messages.createdTitle'
            ),
            detail: this.translationService.translate('categories.messages.savedDetail', {
              name: savedCategory.name
            })
          });
        },
        error: (error) => {
          this.showError(this.translationService.translate('categories.messages.saveError'), error);
        }
      });
  }

  confirmDelete(category: Category): void {
    this.confirmationService.confirm({
      header: this.translationService.translate('categories.deleteDialog.header'),
      message: this.translationService.translate('categories.deleteDialog.message', { name: category.name }),
      acceptLabel: this.translationService.translate('common.actions.delete'),
      rejectLabel: this.translationService.translate('common.buttons.cancel'),
      acceptButtonStyleClass: 'p-button-danger',
      accept: () => {
        this.categoriesApiService.deleteCategory(category.id).subscribe({
          next: () => {
            this.categories.update((categories) => categories.filter((item) => item.id !== category.id));
            this.messageService.add({
              severity: 'success',
              summary: this.translationService.translate('categories.messages.deletedTitle'),
              detail: this.translationService.translate('categories.messages.deletedDetail', {
                name: category.name
              })
            });
          },
          error: (error) => {
            this.showError(this.translationService.translate('categories.messages.deleteError'), error);
          }
        });
      }
    });
  }

  toggleCategoryStatus(category: Category): void {
    const nextStatus = !category.isActive;

    this.isSaving.set(true);

    this.categoriesApiService
      .updateCategory(category.id, {
        name: category.name,
        description: category.description,
        vatRate: category.vatRate,
        isActive: nextStatus
      })
      .pipe(finalize(() => this.isSaving.set(false)))
      .subscribe({
        next: (savedCategory) => {
          this.upsertCategory(savedCategory);
          this.messageService.add({
            severity: 'success',
            summary: this.translationService.translate(
              nextStatus ? 'categories.messages.activatedTitle' : 'categories.messages.deactivatedTitle'
            ),
            detail: this.translationService.translate('categories.messages.statusUpdatedDetail', {
              name: savedCategory.name
            })
          });
        },
        error: (error) => {
          this.showError(this.translationService.translate('categories.messages.statusUpdateError'), error);
        }
      });
  }

  private upsertCategory(savedCategory: Category): void {
    this.categories.update((categories) => {
      const existingIndex = categories.findIndex((category) => category.id === savedCategory.id);

      if (existingIndex === -1) {
        return [savedCategory, ...categories];
      }

      return categories.map((category) => (category.id === savedCategory.id ? savedCategory : category));
    });
  }

  private showError(summary: string, error: unknown): void {
    this.messageService.add({
      severity: 'error',
      summary,
      detail: this.normalizeError(error)
    });
  }

  private normalizeError(error: unknown): string {
    return this.apiErrorService.getMessage(error);
  }
}
