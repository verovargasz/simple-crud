import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterModule } from '@angular/router';
import { ProductService } from '../../services/product.service';
import { Product } from '../../models/product.model';

@Component({
  selector: 'app-product-form',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule],
  templateUrl: './product-form.component.html',
  styleUrls: ['./product-form.component.css']
})
export class ProductFormComponent implements OnInit {
  product: Product = { name: '', price: 0, description: '', category: '', active: true, photos: [] };
  isEdit = false;
  loading = false;
  error = '';
  newPhotoUrl = '';

  constructor(
    private productService: ProductService,
    private route: ActivatedRoute,
    private router: Router
  ) {}

  ngOnInit(): void {
    const id = this.route.snapshot.paramMap.get('id');
    if (id && id !== 'new') {
      this.isEdit = true;
      this.loading = true;
      this.productService.getProduct(+id).subscribe({
        next: (product) => {
          this.product = product;
          if (!this.product.photos) this.product.photos = [];
          this.loading = false;
        },
        error: () => { this.error = 'Could not load product.'; this.loading = false; }
      });
    }
  }

  addPhoto(): void {
    if (this.newPhotoUrl.trim()) {
      this.product.photos.push({
        id: 0, // EF Core handles key generation automatically on save
        url: this.newPhotoUrl.trim(),
        productId: this.product.productId || '' // Maps back to the product object
      });
      this.newPhotoUrl = ''; // Clear out form field input
    }
  }

  removePhoto(index: number): void {
    this.product.photos.splice(index, 1);
  }

  save(): void {
    if (!this.product.name.trim()) { this.error = 'Name is required.'; return; }
    this.loading = true;
    this.error = '';

    const request = this.isEdit
      ? this.productService.updateProduct(this.product.productId!, this.product)
      : this.productService.createProduct(this.product);

    request.subscribe({
      next: () => this.router.navigate(['/products'], { queryParams: { success: this.isEdit ? 'updated' : 'created' } }),
      error: () => { this.error = 'Failed to save product.'; this.loading = false; }
    });
  }
}
