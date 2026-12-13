import React from 'react';
import { Link, useParams } from 'react-router-dom';
import { ArrowLeftIcon, UploadIcon } from 'lucide-react';
import { Button } from '../../components/Button';
import { Input } from '../../components/Input';
import { Select } from '../../components/Select';
import { ImageBox } from '../../components/wireframe/ImageBox';
import { Note } from '../../components/wireframe/Note';
import { useBookForm } from '../../hooks/useBookForm';
import { authors, categories, publishers } from '../../data/catalog';

function FormCard({ title, children }: {title: string;children: React.ReactNode;}) {
  return (
    <section className="rounded-md border border-gray-300 bg-white p-5" aria-label={title}>
      <h2 className="mb-4 font-mono text-[11px] uppercase tracking-wider text-gray-500">{title}</h2>
      <div className="space-y-4">{children}</div>
    </section>);

}

export function AdminBookForm() {
  const { id } = useParams();
  const { existing, values, set, errors, saving, submit } = useBookForm(id ? Number(id) : null);

  const categoryOptions = categories.map((c) => ({
    value: String(c.id),
    label: c.parentCategoryId ? `${categories.find((p) => p.id === c.parentCategoryId)?.name} › ${c.name}` : c.name
  }));

  return (
    <form
      onSubmit={(e) => {
        e.preventDefault();
        submit();
      }}
      noValidate>
      
      <Link to="/admin/books" className="inline-flex items-center gap-1 font-mono text-xs text-gray-600 hover:underline">
        <ArrowLeftIcon size={12} /> Quay lại danh sách
      </Link>
      <div className="mt-2 flex flex-wrap items-end justify-between gap-4">
        <h1 className="text-2xl font-bold">{existing ? `Sửa sách: ${existing.title}` : 'Thêm sách mới'}</h1>
        <div className="flex gap-2">
          <Link to="/admin/books">
            <Button type="button" variant="secondary">Hủy</Button>
          </Link>
          <Button type="submit" loading={saving}>
            {existing ? 'Lưu thay đổi' : 'Tạo sách'}
          </Button>
        </div>
      </div>

      <div className="mt-6 grid gap-6 lg:grid-cols-[1fr_320px]">
        <div className="space-y-6">
          <FormCard title="Thông tin cơ bản">
            <Input label="Tên sách *" value={values.title} onChange={(e) => set('title', e.target.value)} error={errors.title} />
            <div className="grid gap-4 md:grid-cols-2">
              <Input
                label="ISBN *"
                value={values.isbn}
                maxLength={13}
                onChange={(e) => set('isbn', e.target.value.replace(/\D/g, ''))}
                error={errors.isbn}
                helperText="13 chữ số, không trùng" />
              
              <Input
                label="SKU *"
                value={values.sku}
                onChange={(e) => set('sku', e.target.value)}
                error={errors.sku}
                helperText="Mã kho nội bộ, không trùng" />
              
            </div>
            <div>
              <label htmlFor="desc" className="mb-1 block text-sm font-medium text-gray-700">Mô tả</label>
              <textarea
                id="desc"
                rows={4}
                value={values.description}
                onChange={(e) => set('description', e.target.value)}
                className="w-full rounded border border-gray-300 px-3 py-2 text-sm focus:border-gray-500 focus:outline-none" />
              
            </div>
          </FormCard>

          <FormCard title="Phân loại (quan hệ nhiều – nhiều)">
            <Select
              label="Tác giả"
              required
              multiple
              searchable
              options={authors.map((a) => ({ value: String(a.id), label: a.fullName }))}
              value={values.authorIds}
              onChange={(v) => set('authorIds', v as string[])}
              error={errors.authorIds}
              placeholder="Chọn tác giả" />
            
            <Select
              label="Danh mục"
              required
              multiple
              searchable
              options={categoryOptions}
              value={values.categoryIds}
              onChange={(v) => set('categoryIds', v as string[])}
              error={errors.categoryIds}
              placeholder="Chọn danh mục" />
            
            <Select
              label="Nhà xuất bản"
              required
              options={publishers.map((p) => ({ value: String(p.id), label: p.name }))}
              value={values.publisherId}
              onChange={(v) => set('publisherId', v as string)}
              error={errors.publisherId}
              placeholder="Chọn NXB" />
            
            <Note>BookAuthors & BookCategories: Composite PK (BookId, AuthorId) / (BookId, CategoryId).</Note>
          </FormCard>

          <FormCard title="Giá & tồn kho">
            <div className="grid gap-4 md:grid-cols-3">
              <Input
                label="Giá gốc (đ) *"
                type="number"
                min={1}
                value={values.originalPrice}
                onChange={(e) => set('originalPrice', e.target.value)}
                error={errors.originalPrice} />
              
              <Input
                label="Giá bán (đ) *"
                type="number"
                min={1}
                value={values.salePrice}
                onChange={(e) => set('salePrice', e.target.value)}
                error={errors.salePrice} />
              
              <Input
                label="Tồn kho *"
                type="number"
                min={0}
                value={values.stockQuantity}
                onChange={(e) => set('stockQuantity', e.target.value)}
                error={errors.stockQuantity} />
              
            </div>
            <div className="grid gap-4 md:grid-cols-2">
              <Input label="Số trang" type="number" min={1} value={values.pages} onChange={(e) => set('pages', e.target.value)} />
              <Input label="Năm xuất bản" type="number" value={values.publishYear} onChange={(e) => set('publishYear', e.target.value)} />
            </div>
            <Note>OriginalPrice &gt; 0 · 0 &lt; SalePrice ≤ OriginalPrice · StockQuantity ≥ 0 (= 0 thì cửa hàng khóa nút Mua).</Note>
          </FormCard>
        </div>

        <div className="space-y-6">
          <FormCard title="Ảnh bìa">
            <ImageBox className="aspect-[3/4] w-full" label="Kéo thả ảnh vào đây" />
            <Button type="button" variant="secondary" size="small" leftIcon={<UploadIcon size={14} />} className="w-full">
              Tải ảnh lên
            </Button>
          </FormCard>
          <FormCard title="Chỉ số tự động">
            <dl className="space-y-2 text-sm">
              <div className="flex justify-between">
                <dt className="text-gray-600">AverageRating</dt>
                <dd className="font-mono">{existing ? existing.averageRating.toFixed(1) : '—'}</dd>
              </div>
              <div className="flex justify-between">
                <dt className="text-gray-600">ReviewCount</dt>
                <dd className="font-mono">{existing?.reviewCount ?? 0}</dd>
              </div>
              <div className="flex justify-between">
                <dt className="text-gray-600">Trạng thái</dt>
                <dd className="font-mono">{existing?.isDeleted ? 'Đã xóa mềm' : 'Đang bán'}</dd>
              </div>
            </dl>
            <p className="font-mono text-[11px] text-gray-500">Chỉ đọc — cập nhật khi khách viết Review.</p>
          </FormCard>
        </div>
      </div>
    </form>);

}