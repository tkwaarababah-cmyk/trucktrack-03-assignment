import { Routes } from '@angular/router';
import { PublicLayout } from './Layout/public-layout/public-layout';
import { Home } from './Pages/home/home';
import { authGuard } from './core/guards/auth.guard';
import { roleGuard } from './core/guards/role.guard';

export const routes: Routes = [
  {
    path: '',
    component: PublicLayout, // Loads header footer and pages template CSS applies only to the pages in children..
    children: [
      { path: '', component: Home },
      { path: 'about', loadComponent: () => import('./Pages/about/about').then((m) => m.About) },
      { path: 'contact', loadComponent: () => import('./Pages/contact/contact').then((m) => m.Contact) },
    ],
  },
  {
    // full-screen design with its own header/footer, so it lives outside PublicLayout
    path: 'login',
    loadComponent: () => import('./Pages/login/login').then((m) => m.Login),
  },
  {
    path: 'change-password',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./Pages/change-password/change-password').then((m) => m.ChangePassword),
  },
  {
    path: 'register',
    loadComponent: () => import('./Pages/register/register').then((m) => m.Register),
  },
    {
    path: 'forgot-password',
    loadComponent: () => import('./Pages/forgot-password/forgot-password').then((m) => m.ForgotPassword),
  },
  {
    path: 'reset-password',
    loadComponent: () => import('./Pages/reset-password/reset-password').then((m) => m.ResetPassword),
  },
  {
    path: 'admin',
    canActivate: [roleGuard(['Admin', 'Dispatcher'])],
    loadChildren: () => import('./Pages/admin/admin.routes').then((m) => m.adminRoutes),
  },
  {
    path: 'track/:token',
    loadComponent: () => import('./Pages/track-trip/track-trip').then((m) => m.TrackTrip),
  },
  {
    // driver pages share the driver navbar
    path: '',
    loadComponent: () => import('./Layout/driver-layout/driver-layout').then((m) => m.DriverLayout),
    children: [
      {
        path: 'profile',
        canActivate: [authGuard],
        loadComponent: () => import('./Pages/admin/profile/profile').then((m) => m.Profile),
      },
      {
        path: 'my-dashboard',
        canActivate: [roleGuard(['Driver'])],
        loadComponent: () => import('./Pages/my-trip/driver-dashboard/driver-dashboard').then((m) => m.DriverDashboardCards),
      },
      {
        path: 'my-trips',
        canActivate: [roleGuard(['Driver'])],
        loadComponent: () => import('./Pages/my-trip/my-trip').then((m) => m.MyTrips),
      },
      {
        path: 'my-trips/:id',
        canActivate: [roleGuard(['Driver'])],
        loadComponent: () =>
          import('./Pages/my-trip-details/my-trip-details').then((m) => m.MyTripDetailsPage),
      },
        
    ],
  },
];
