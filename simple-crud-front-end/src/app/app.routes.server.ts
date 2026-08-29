import { RenderMode, ServerRoute } from '@angular/ssr';

export const serverRoutes: ServerRoute[] = [
  // Static routes can be prerendered
  { path: '',              renderMode: RenderMode.Prerender },
  { path: 'products',         renderMode: RenderMode.Prerender },
  { path: 'products/new',     renderMode: RenderMode.Prerender },

  // Dynamic route — id is not known at build time, must be server-rendered
  { path: 'products/:id/edit', renderMode: RenderMode.Server },
];
