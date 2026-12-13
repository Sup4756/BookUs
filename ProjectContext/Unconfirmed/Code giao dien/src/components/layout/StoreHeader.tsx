import React, { useState } from 'react';
import { Link, NavLink, useNavigate } from 'react-router-dom';
import { BookOpenIcon, PackageIcon, SearchIcon, ShoppingCartIcon, UserIcon } from 'lucide-react';
import { Input } from '../Input';
import { useStore } from '../../contexts/StoreContext';
import { categories } from '../../data/catalog';

export function StoreHeader() {
  const { cartCount } = useStore();
  const navigate = useNavigate();
  const [query, setQuery] = useState('');
  const rootCategories = categories.filter((c) => c.parentCategoryId === null);

  return (
    <header className="sticky top-0 z-30 border-b border-gray-300 bg-white">
      <div className="mx-auto flex max-w-7xl items-center gap-6 px-6 py-3">
        <Link to="/" className="flex shrink-0 items-center gap-2 font-extrabold tracking-tight text-gray-900">
          <span className="flex h-8 w-8 items-center justify-center rounded border-2 border-gray-800">
            <BookOpenIcon size={16} />
          </span>
          BOOKSTORE
        </Link>
        <form
          className="flex-1"
          role="search"
          onSubmit={(e) => {
            e.preventDefault();
            navigate(`/books?q=${encodeURIComponent(query)}`);
          }}>
          
          <Input
            aria-label="Tìm kiếm sách"
            placeholder="Tìm theo tên sách, tác giả, ISBN..."
            value={query}
            onChange={(e) => setQuery(e.target.value)}
            startAdornment={<SearchIcon size={16} />} />
          
        </form>
        <nav className="flex items-center gap-1" aria-label="Tài khoản">
          <Link
            to="/orders"
            className="flex items-center gap-2 rounded px-3 py-2 text-sm text-gray-700 hover:bg-gray-100">
            
            <PackageIcon size={18} />
            <span className="hidden lg:inline">Đơn hàng</span>
          </Link>
          <Link
            to="/cart"
            className="relative flex items-center gap-2 rounded px-3 py-2 text-sm text-gray-700 hover:bg-gray-100"
            aria-label={`Giỏ hàng, ${cartCount} sản phẩm`}>
            
            <ShoppingCartIcon size={18} />
            <span className="hidden lg:inline">Giỏ hàng</span>
            {cartCount > 0 &&
            <span className="absolute -top-0.5 left-6 flex h-4 min-w-4 items-center justify-center rounded-full bg-gray-800 px-1 font-mono text-[10px] text-white">
                {cartCount}
              </span>
            }
          </Link>
          <div className="ml-2 flex items-center gap-2 border-l border-gray-200 pl-4">
            <span className="flex h-8 w-8 items-center justify-center rounded-full border border-gray-300 bg-gray-100">
              <UserIcon size={16} className="text-gray-500" />
            </span>
            <div className="hidden leading-tight md:block">
              <p className="text-sm font-medium">Thái</p>
              <p className="font-mono text-[10px] text-gray-500">Bạc · 1.250 F-Point</p>
            </div>
          </div>
        </nav>
      </div>
      <div className="border-t border-gray-200">
        <nav className="mx-auto flex max-w-7xl gap-1 overflow-x-auto px-6 py-1.5" aria-label="Danh mục">
          <NavLink
            to="/books"
            className="whitespace-nowrap rounded px-3 py-1.5 font-mono text-xs text-gray-600 hover:bg-gray-100">
            
            Tất cả sách
          </NavLink>
          {rootCategories.map((c) =>
          <Link
            key={c.id}
            to={`/books?category=${c.id}`}
            className="whitespace-nowrap rounded px-3 py-1.5 font-mono text-xs text-gray-600 hover:bg-gray-100">
            
              {c.name}
            </Link>
          )}
        </nav>
      </div>
    </header>);

}