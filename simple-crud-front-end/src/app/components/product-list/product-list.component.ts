import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, RouterModule } from '@angular/router';
import { ProductService } from '../../services/product.service';
import { Product } from '../../models/product.model';

@Component({
  selector: 'app-product-list',
  standalone: true,
  imports: [CommonModule, RouterModule],
  templateUrl: './product-list.component.html',
  styleUrls: ['./product-list.component.css']
})
export class ProductListComponent implements OnInit {
  products: Product[] = [];
  loading = true;
  error = '';
  successMessage = '';

  constructor(
    private productService: ProductService,
    private route: ActivatedRoute   // ← added
  ) {}

  ngOnInit(): void {
    // Read ?success=created|updated from the URL after a form save
    const success = this.route.snapshot.queryParamMap.get('success');
    if (success === 'created') this.showSuccess('Product created.');
    if (success === 'updated') this.showSuccess('Product updated.');

    this.loadProducts();
  }

  loadProducts(): void {
    this.loading = true;
    this.error = '';
    this.productService.getProducts().subscribe({
      next: (products) => {
        this.products = products;
        this.loading = false;
      },
      error: () => {
        this.error = 'Could not load products. Is the API running?';
        this.loading = false;
      }
    });
  }

  deleteProduct(id: string): void {
    if (!confirm('Delete this product?')) return;
    this.productService.deleteProduct(id).subscribe({
      next: () => {
        this.products = this.products.filter(i => i.productId !== id);
        this.showSuccess('Product deleted.');
      },
      error: () => this.error = 'Failed to delete product.'
    });
  }

  showSuccess(msg: string): void {
    this.successMessage = msg;
    setTimeout(() => this.successMessage = '', 3000);
  }
}
