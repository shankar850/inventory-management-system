import { Component, OnInit, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ProductDetail } from '../../models/product-detail';
import { StockMovement } from '../../models/stock';
import { ProductApi } from '../../services/product-api';

@Component({
  selector: 'app-stock-adjust',
  imports: [ReactiveFormsModule, RouterLink, DatePipe],
  templateUrl: './stock-adjust.html',
  styleUrl: './stock-adjust.css'
})
export class StockAdjust implements OnInit {
  private fb = inject(FormBuilder);
  private api = inject(ProductApi);
  private route = inject(ActivatedRoute);

  productId = 0;
  product = signal<ProductDetail | null>(null);
  movements = signal<StockMovement[]>([]);
  errorMessage = signal('');
  successMessage = signal('');

  form = this.fb.nonNullable.group({
    quantityChange: [0, [Validators.required]],
    reason: ['', [Validators.required, Validators.maxLength(200)]]
  });

  ngOnInit(): void {
    this.productId = Number(this.route.snapshot.paramMap.get('id'));
    this.load();
  }

  private load(): void {
    this.api.getById(this.productId).subscribe({
      next: p => this.product.set(p),
      error: () => this.errorMessage.set('Could not load the product.')
    });

    this.api.getMovements(this.productId).subscribe({
      next: m => this.movements.set(m),
      error: () => this.errorMessage.set('Could not load the history.')
    });
  }

  toUtc(value: string): string {
    return value.endsWith('Z') ? value : value + 'Z';
  }

  save(): void {
    this.errorMessage.set('');
    this.successMessage.set('');

    const v = this.form.getRawValue();

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    if (v.quantityChange === 0) {
      this.errorMessage.set('Enter a quantity change other than 0.');
      return;
    }

    this.api.adjustStock(this.productId, { quantityChange: v.quantityChange, reason: v.reason.trim() }).subscribe({
      next: () => {
        this.successMessage.set('Stock updated.');
        this.form.reset({ quantityChange: 0, reason: '' });
        this.load();
      },
      error: (err: HttpErrorResponse) =>
        this.errorMessage.set(err.error?.message ?? 'Could not update the stock.')
    });
  }
}