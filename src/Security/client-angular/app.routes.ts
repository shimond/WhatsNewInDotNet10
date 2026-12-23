import { Routes } from '@angular/router';
import { ProductsComponent } from './products.component';

export const routes: Routes = [
  { path: '', component: ProductsComponent },
  // login and forbidden pages of your app:
  // { path: 'login', component: LoginComponent },
  // { path: 'forbidden', component: ForbiddenComponent },
];
