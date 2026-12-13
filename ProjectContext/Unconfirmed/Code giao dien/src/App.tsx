import React from 'react';
import { BrowserRouter, Route, Routes } from 'react-router-dom';
import { StoreProvider } from './contexts/StoreContext';
import { AnnotationProvider } from './contexts/AnnotationContext';
import { StoreLayout } from './components/layout/StoreLayout';
import { AdminLayout } from './components/layout/AdminLayout';
import { ScreenMap } from './components/layout/ScreenMap';
import { Home } from './pages/Home';
import { BookList } from './pages/BookList';
import { BookDetail } from './pages/BookDetail';
import { Cart } from './pages/Cart';
import { Checkout } from './pages/Checkout';
import { MyOrders } from './pages/MyOrders';
import { AdminBooks } from './pages/admin/AdminBooks';
import { AdminBookForm } from './pages/admin/AdminBookForm';
import { AdminOrders } from './pages/admin/AdminOrders';

type AppProps = {
  /** Hiện/ẩn các ghi chú ràng buộc nghiệp vụ trên wireframe */
  showAnnotations?: boolean;
};

export function App({ showAnnotations = false }: AppProps) {
  return (
    <BrowserRouter>
      <StoreProvider>
        <AnnotationProvider show={showAnnotations}>
          <Routes>
            <Route element={<StoreLayout />}>
              <Route path="/" element={<Home />} />
              <Route path="/books" element={<BookList />} />
              <Route path="/books/:id" element={<BookDetail />} />
              <Route path="/cart" element={<Cart />} />
              <Route path="/checkout" element={<Checkout />} />
              <Route path="/orders" element={<MyOrders />} />
              <Route path="*" element={<Home />} />
            </Route>
            <Route path="/admin" element={<AdminLayout />}>
              <Route index element={<AdminBooks />} />
              <Route path="books" element={<AdminBooks />} />
              <Route path="books/new" element={<AdminBookForm key="new" />} />
              <Route path="books/:id/edit" element={<AdminBookForm />} />
              <Route path="orders" element={<AdminOrders />} />
            </Route>
          </Routes>
          <ScreenMap />
        </AnnotationProvider>
      </StoreProvider>
    </BrowserRouter>);

}