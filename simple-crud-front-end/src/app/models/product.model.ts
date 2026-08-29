export interface Product {
  productId?: string;
  name: string;
  price: number;
  description?: string;
  category?: string;
  active: boolean;
  photos: Photo[];
}

export interface Photo {
  id: number;
  url: string;
  productId: string;
}
