import React from 'react';
import { Link, NavLink, Outlet } from 'react-router-dom';
import {
  BookOpenIcon,
  FolderTreeIcon,
  LayoutDashboardIcon,
  LogOutIcon,
  ReceiptIcon,
  ShieldAlertIcon,
  TagIcon,
  UsersIcon } from
'lucide-react';

const navItems = [
{ to: '/admin/books', label: 'Quản lý sách', icon: BookOpenIcon, enabled: true },
{ to: '/admin/orders', label: 'Quản lý đơn hàng', icon: ReceiptIcon, enabled: true },
{ to: '#', label: 'Danh mục', icon: FolderTreeIcon, enabled: false },
{ to: '#', label: 'Tác giả / NXB', icon: UsersIcon, enabled: false },
{ to: '#', label: 'Khuyến mãi', icon: TagIcon, enabled: false },
{ to: '#', label: 'Kiểm duyệt', icon: ShieldAlertIcon, enabled: false }];


export function AdminLayout() {
  return (
    <div className="flex min-h-screen w-full bg-[#f5f5f7] text-[#1f2933]">
      <aside className="sticky top-0 hidden h-screen w-60 shrink-0 flex-col border-r border-gray-300 bg-white md:flex">
        <div className="flex items-center gap-2 border-b border-gray-200 px-5 py-4 font-extrabold tracking-tight">
          <span className="flex h-7 w-7 items-center justify-center rounded border-2 border-gray-800">
            <LayoutDashboardIcon size={14} />
          </span>
          ADMIN
        </div>
        <nav className="flex-1 space-y-1 p-3" aria-label="Quản trị">
          {navItems.map(({ to, label, icon: Icon, enabled }) =>
          enabled ?
          <NavLink
            key={label}
            to={to}
            className={({ isActive }) =>
            `flex items-center gap-3 rounded px-3 py-2 text-sm ${
            isActive ? 'bg-gray-900 text-white' : 'text-gray-700 hover:bg-gray-100'}`

            }>
            
                <Icon size={16} />
                {label}
              </NavLink> :

          <span
            key={label}
            className="flex cursor-not-allowed items-center gap-3 rounded px-3 py-2 text-sm text-gray-400"
            title="Ngoài phạm vi wireframe này">
            
                <Icon size={16} />
                {label}
              </span>

          )}
        </nav>
        <div className="border-t border-gray-200 p-3">
          <Link to="/" className="flex items-center gap-3 rounded px-3 py-2 text-sm text-gray-600 hover:bg-gray-100">
            <LogOutIcon size={16} />
            Về trang cửa hàng
          </Link>
        </div>
      </aside>
      <main className="min-w-0 flex-1 px-8 py-8">
        <Outlet />
      </main>
    </div>);

}