import React, { useState } from 'react';
import { NavLink } from 'react-router-dom';
import { LayersIcon, XIcon } from 'lucide-react';

const screens = [
{ group: 'Khách hàng', items: [
  { to: '/', label: '01 · Trang chủ' },
  { to: '/books', label: '02 · Danh sách & lọc sách' },
  { to: '/books/1', label: '03 · Chi tiết sách' },
  { to: '/cart', label: '04 · Giỏ hàng' },
  { to: '/checkout', label: '05 · Đặt hàng & Thanh toán' },
  { to: '/orders', label: '06 · Theo dõi / Hủy đơn' }]
},
{ group: 'Quản trị viên', items: [
  { to: '/admin/books', label: '07 · Quản lý sách' },
  { to: '/admin/books/new', label: '08 · Thêm / Sửa sách' },
  { to: '/admin/orders', label: '09 · Quản lý đơn hàng' }]
}];


/** Bảng điều hướng giữa các màn hình wireframe */
export function ScreenMap() {
  const [open, setOpen] = useState(false);
  return (
    <div className="fixed bottom-4 right-4 z-50">
      {open ?
      <div className="w-64 rounded-md border border-gray-400 bg-white p-3 shadow-sm">
          <div className="mb-2 flex items-center justify-between">
            <p className="font-mono text-[11px] uppercase tracking-wider text-gray-500">Sơ đồ màn hình</p>
            <button
            type="button"
            onClick={() => setOpen(false)}
            className="rounded p-1 text-gray-500 hover:bg-gray-100"
            aria-label="Đóng sơ đồ màn hình">
            
              <XIcon size={14} />
            </button>
          </div>
          {screens.map((g) =>
        <div key={g.group} className="mb-2 last:mb-0">
              <p className="px-2 pb-1 pt-1.5 text-xs font-semibold text-gray-800">{g.group}</p>
              {g.items.map((s) =>
          <NavLink
            key={s.to}
            to={s.to}
            end
            className={({ isActive }) =>
            `block rounded px-2 py-1 font-mono text-xs ${
            isActive ? 'bg-gray-900 text-white' : 'text-gray-600 hover:bg-gray-100'}`

            }>
            
                  {s.label}
                </NavLink>
          )}
            </div>
        )}
        </div> :

      <button
        type="button"
        onClick={() => setOpen(true)}
        className="flex items-center gap-2 rounded-full border border-gray-400 bg-white px-4 py-2 font-mono text-xs text-gray-700 shadow-sm hover:bg-gray-50">
        
          <LayersIcon size={14} />
          Sơ đồ màn hình
        </button>
      }
    </div>);

}