import React from 'react';
import { Outlet } from 'react-router-dom';
import { StoreHeader } from './StoreHeader';

export function StoreLayout() {
  return (
    <div className="min-h-screen w-full bg-[#f5f5f7] text-[#1f2933]">
      <StoreHeader />
      <main className="mx-auto max-w-7xl px-6 py-8">
        <Outlet />
      </main>
      <footer className="border-t border-gray-300 bg-white">
        <div className="mx-auto grid max-w-7xl grid-cols-2 gap-6 px-6 py-8 font-mono text-xs text-gray-500 md:grid-cols-4">
          <div>
            <p className="mb-2 font-sans text-sm font-bold text-gray-800">BOOKSTORE</p>
            <p>Nhà sách trực tuyến & cộng đồng đọc sách</p>
          </div>
          <div className="space-y-1.5">
            <p className="font-sans text-sm font-semibold text-gray-700">Hỗ trợ</p>
            <p>Chính sách đổi trả</p>
            <p>Phương thức vận chuyển</p>
          </div>
          <div className="space-y-1.5">
            <p className="font-sans text-sm font-semibold text-gray-700">Thanh toán</p>
            <p>VNPAY · COD</p>
          </div>
          <div className="space-y-1.5">
            <p className="font-sans text-sm font-semibold text-gray-700">Liên hệ</p>
            <p>hotro@bookstore.vn</p>
            <p>1900 1234</p>
          </div>
        </div>
      </footer>
    </div>);

}