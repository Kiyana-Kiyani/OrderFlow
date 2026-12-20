import { Route, Routes } from 'react-router'
import { RequireAuth } from '@/auth/RequireAuth'
import { Layout } from '@/components/Layout'
import { CheckoutPage } from '@/pages/CheckoutPage'
import { CourierDashboardPage } from '@/pages/CourierDashboardPage'
import { HomePage } from '@/pages/HomePage'
import { LoginPage } from '@/pages/LoginPage'
import { MyOrdersPage } from '@/pages/MyOrdersPage'
import { NotFoundPage } from '@/pages/NotFoundPage'
import { OrderDetailsPage } from '@/pages/OrderDetailsPage'
import { OwnerDashboardPage } from '@/pages/OwnerDashboardPage'
import { OwnerRestaurantPage } from '@/pages/OwnerRestaurantPage'
import { PrivacyPage } from '@/pages/PrivacyPage'
import { RegisterPage } from '@/pages/RegisterPage'
import { RestaurantPage } from '@/pages/RestaurantPage'
import { RestaurantsPage } from '@/pages/RestaurantsPage'

function App() {
  return (
    <Routes>
      <Route element={<Layout />}>
        <Route index element={<HomePage />} />
        <Route path="login" element={<LoginPage />} />
        <Route path="register" element={<RegisterPage />} />
        <Route path="restaurants" element={<RestaurantsPage />} />
        <Route path="restaurants/:restaurantId" element={<RestaurantPage />} />
        <Route
          path="orders"
          element={
            <RequireAuth roles={['Customer']}>
              <MyOrdersPage />
            </RequireAuth>
          }
        />
        <Route
          path="orders/:orderId"
          element={
            <RequireAuth roles={['Customer']}>
              <OrderDetailsPage />
            </RequireAuth>
          }
        />
        <Route
          path="checkout"
          element={
            <RequireAuth roles={['Customer']}>
              <CheckoutPage />
            </RequireAuth>
          }
        />
        <Route
          path="owner"
          element={
            <RequireAuth roles={['Owner']}>
              <OwnerDashboardPage />
            </RequireAuth>
          }
        />
        <Route
          path="owner/restaurants/:restaurantId"
          element={
            <RequireAuth roles={['Owner']}>
              <OwnerRestaurantPage />
            </RequireAuth>
          }
        />
        <Route
          path="courier"
          element={
            <RequireAuth roles={['Courier']}>
              <CourierDashboardPage />
            </RequireAuth>
          }
        />
        <Route path="privacy" element={<PrivacyPage />} />
        <Route path="*" element={<NotFoundPage />} />
      </Route>
    </Routes>
  )
}

export default App
