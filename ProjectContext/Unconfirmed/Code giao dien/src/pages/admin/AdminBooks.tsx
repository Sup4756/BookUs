import React, { useMemo, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { PencilIcon, PlusIcon, RotateCcwIcon, SearchIcon, Trash2Icon } from 'lucide-react';
import { Button } from '../../components/Button';
import { Input } from '../../components/Input';
import { Select } from '../../components/Select';
import { Badge } from '../../components/Badge';
import { ImageBox } from '../../components/wireframe/ImageBox';
import { Note } from '../../components/wireframe/Note';
import { useStore } from '../../contexts/StoreContext';
import { authors, categories } from '../../data/catalog';
import { formatVnd } from '../../utils/format';

type StatusFilter = 'all' | 'active' | 'out' | 'deleted';

const statusOptions = [
{ value: 'all', label: 'Tất cả trạng thái' },
{ value: 'active', label: 'Đang bán' },
{ value: 'out', label: 'Hết hàng' },
{ value: 'deleted', label: 'Đã xóa mềm' }];


export function AdminBooks() {
  const { books, toggleDeleteBook } = useStore();
  const navigate = useNavigate();
  const [query, setQuery] = useState('');
  const [status, setStatus] = useState<StatusFilter>('all');
  const [category, setCategory] = useState('all');
  const [confirmId, setConfirmId] = useState<number | null>(null);

  const stats = [
  { label: 'Tổng đầu sách', value: books.filter((b) => !b.isDeleted).length },
  { label: 'Hết hàng', value: books.filter((b) => !b.isDeleted && b.stockQuantity === 0).length },
  { label: 'Sắp hết (≤ 10)', value: books.filter((b) => !b.isDeleted && b.stockQuantity > 0 && b.stockQuantity <= 10).length },
  { label: 'Đã xóa mềm', value: books.filter((b) => b.isDeleted).length }];


  const rows = useMemo(() => {
    const q = query.trim().toLowerCase();
    return books.filter((b) => {
      if (q && !b.title.toLowerCase().includes(q) && !b.isbn.includes(q) && !b.sku.toLowerCase().includes(q)) return false;
      if (category !== 'all' && !b.categoryIds.includes(Number(category))) return false;
      if (status === 'active' && (b.isDeleted || b.stockQuantity === 0)) return false;
      if (status === 'out' && (b.isDeleted || b.stockQuantity > 0)) return false;
      if (status === 'deleted' && !b.isDeleted) return false;
      return true;
    });
  }, [books, query, status, category]);

  return (
    <div>
      <div className="flex flex-wrap items-end justify-between gap-4">
        <div>
          <p className="font-mono text-[11px] uppercase tracking-wider text-gray-500">Quản trị / Sách</p>
          <h1 className="text-2xl font-bold">Quản lý sách</h1>
        </div>
        <Button leftIcon={<PlusIcon size={16} />} onClick={() => navigate('/admin/books/new')}>
          Thêm sách mới
        </Button>
      </div>

      <div className="mt-6 grid grid-cols-2 gap-3 lg:grid-cols-4">
        {stats.map((s) =>
        <div key={s.label} className="rounded-md border border-gray-300 bg-white px-4 py-3">
            <p className="font-mono text-[11px] text-gray-500">{s.label}</p>
            <p className="mt-1 text-2xl font-extrabold">{s.value}</p>
          </div>
        )}
      </div>

      <section className="mt-6 rounded-md border border-gray-300 bg-white">
        <div className="grid gap-3 border-b border-gray-200 p-4 md:grid-cols-[1fr_200px_200px]">
          <Input
            aria-label="Tìm sách"
            placeholder="Tìm theo tên, ISBN, SKU..."
            value={query}
            onChange={(e) => setQuery(e.target.value)}
            startAdornment={<SearchIcon size={16} />} />
          
          <Select
            options={[{ value: 'all', label: 'Tất cả danh mục' }, ...categories.map((c) => ({ value: String(c.id), label: c.name }))]}
            value={category}
            onChange={(v) => setCategory(v as string)} />
          
          <Select options={statusOptions} value={status} onChange={(v) => setStatus(v as StatusFilter)} />
        </div>

        <div className="overflow-x-auto">
          <table className="w-full min-w-[900px] text-sm">
            <thead>
              <tr className="border-b border-gray-200 text-left font-mono text-[11px] uppercase tracking-wider text-gray-500">
                <th className="px-4 py-3 font-normal">Sách</th>
                <th className="px-4 py-3 font-normal">ISBN / SKU</th>
                <th className="px-4 py-3 text-right font-normal">Giá bán / Giá gốc</th>
                <th className="px-4 py-3 text-right font-normal">Tồn kho</th>
                <th className="px-4 py-3 text-right font-normal">Đánh giá</th>
                <th className="px-4 py-3 font-normal">Trạng thái</th>
                <th className="px-4 py-3 text-right font-normal">Thao tác</th>
              </tr>
            </thead>
            <tbody>
              {rows.length === 0 &&
              <tr>
                  <td colSpan={7} className="py-16 text-center font-mono text-xs text-gray-500">
                    Không có sách phù hợp bộ lọc
                  </td>
                </tr>
              }
              {rows.map((b) =>
              <tr key={b.id} className={`border-b border-dashed border-gray-200 ${b.isDeleted ? 'bg-gray-50 text-gray-400' : ''}`}>
                  <td className="px-4 py-3">
                    <div className="flex items-center gap-3">
                      <ImageBox className="h-12 w-9 shrink-0" label="" />
                      <div className="min-w-0">
                        <p className="max-w-[240px] truncate font-semibold">{b.title}</p>
                        <p className="font-mono text-[11px] text-gray-500">
                          {b.authorIds.map((id) => authors.find((a) => a.id === id)?.fullName).join(', ')}
                        </p>
                      </div>
                    </div>
                  </td>
                  <td className="px-4 py-3 font-mono text-xs">
                    <p>{b.isbn}</p>
                    <p className="text-gray-500">{b.sku}</p>
                  </td>
                  <td className="px-4 py-3 text-right">
                    <p className="font-semibold">{formatVnd(b.salePrice)}</p>
                    <p className="font-mono text-[11px] text-gray-400">{formatVnd(b.originalPrice)}</p>
                  </td>
                  <td className="px-4 py-3 text-right font-mono">
                    <span className={b.stockQuantity === 0 ? 'text-red-600' : b.stockQuantity <= 10 ? 'text-amber-600' : ''}>
                      {b.stockQuantity}
                    </span>
                  </td>
                  <td className="px-4 py-3 text-right font-mono text-xs">
                    {b.averageRating.toFixed(1)}★ <span className="text-gray-400">({b.reviewCount})</span>
                  </td>
                  <td className="px-4 py-3">
                    {b.isDeleted ?
                  <Badge variant="secondary" style="bordered" size="small">Đã xóa mềm</Badge> :
                  b.stockQuantity === 0 ?
                  <Badge variant="error" style="bordered" size="small">Hết hàng</Badge> :

                  <Badge variant="success" style="bordered" size="small">Đang bán</Badge>
                  }
                  </td>
                  <td className="px-4 py-3">
                    {confirmId === b.id ?
                  <div className="flex items-center justify-end gap-1">
                        <span className="mr-1 text-xs text-gray-600">Ẩn sách?</span>
                        <Button
                      size="small"
                      variant="destructive"
                      onClick={() => {
                        toggleDeleteBook(b.id);
                        setConfirmId(null);
                      }}>
                      
                          Xóa
                        </Button>
                        <Button size="small" variant="tertiary" onClick={() => setConfirmId(null)}>
                          Hủy
                        </Button>
                      </div> :

                  <div className="flex items-center justify-end gap-1">
                        <Link to={`/admin/books/${b.id}/edit`}>
                          <Button size="small" variant="tertiary" iconOnly={<PencilIcon size={14} />} aria-label={`Sửa ${b.title}`} />
                        </Link>
                        {b.isDeleted ?
                    <Button
                      size="small"
                      variant="tertiary"
                      iconOnly={<RotateCcwIcon size={14} />}
                      aria-label={`Khôi phục ${b.title}`}
                      onClick={() => toggleDeleteBook(b.id)} /> :


                    <Button
                      size="small"
                      variant="tertiary"
                      iconOnly={<Trash2Icon size={14} />}
                      aria-label={`Xóa ${b.title}`}
                      onClick={() => setConfirmId(b.id)} />

                    }
                      </div>
                  }
                  </td>
                </tr>
              )}
            </tbody>
          </table>
        </div>
        <div className="flex items-center justify-between border-t border-gray-200 px-4 py-3 font-mono text-xs text-gray-500">
          <span>Hiển thị {rows.length} / {books.length} sách</span>
          <span>Trang 1 / 1</span>
        </div>
      </section>

      <div className="mt-4 grid gap-2 md:grid-cols-2">
        <Note>Xóa = Xóa mềm (IsDeleted = 1): sách ẩn khỏi cửa hàng nhưng vẫn giữ lịch sử OrderDetails. Có thể khôi phục.</Note>
        <Note>AverageRating & ReviewCount do hệ thống cập nhật khi có Review mới — Admin không sửa tay.</Note>
      </div>
    </div>);

}