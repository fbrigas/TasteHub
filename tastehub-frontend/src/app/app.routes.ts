import { Routes } from '@angular/router';

import { SuggestIngredient } from './pages/suggest-ingredient/suggest-ingredient';
import { Home } from './pages/home/home';
import { Login } from './pages/login/login';
import { Register } from './pages/register/register';
import { RecipeDetail } from './pages/recipe-detail/recipe-detail';
import { CreateRecipe } from './pages/create-recipe/create-recipe';
import { MyRecipes } from './pages/my-recipes/my-recipes';
import { EditRecipe } from './pages/edit-recipe/edit-recipe';
import { AdminDashboard } from './pages/admin-dashboard/admin-dashboard';
import { Favorites } from './pages/favorites/favorites';

import { authGuard } from './guards/auth.guard';
import { adminGuard } from './guards/admin.guard';

export const routes: Routes = [
  { path: '', component: Home },

  { path: 'login', component: Login },
  { path: 'register', component: Register },

  {
    path: 'recipes/create',
    component: CreateRecipe,
    canActivate: [authGuard],
  },
  {
    path: 'my-recipes',
    component: MyRecipes,
    canActivate: [authGuard],
  },
  {
    path: 'admin',
    component: AdminDashboard,
    canActivate: [adminGuard],
  },
  {
    path: 'recipes/:id/edit',
    component: EditRecipe,
    canActivate: [authGuard],
  },
  {
    path: 'recipes/:id',
    component: RecipeDetail,
  },
  {
    path: 'favorites',
    component: Favorites,
    canActivate: [authGuard],
  },
  {
    path: 'ingredients/suggest',
    component: SuggestIngredient,
    canActivate: [authGuard],
  },

  { path: '**', redirectTo: '' },
];
