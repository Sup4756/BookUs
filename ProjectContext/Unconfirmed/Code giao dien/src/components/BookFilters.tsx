import React from 'react';
import { Checkbox } from './Checkbox';
import { Input } from './Input';
import { Radio, RadioGroup } from './RadioGroup';
import { Button } from './Button';
import { Note } from './wireframe/Note';
import { authors, categories, publishers } from '../data/catalog';
import type { BookFilterState } from '../hooks/useBookFilters';

type BookFiltersProps = {
  filters: BookFilterState;
  onToggle: (key: 'categoryIds' | 'authorIds' | 'publisherIds', id: number) => void;
  onChange: (patch: Partial<BookFilterState>) => void;
  onReset: () => void;
};

function Section({ title, children }: {title: string;children: React.ReactNode;}) {
  return (
    <div className="border-b border-dashed border-gray-300 pb-4">
      <h3 className="mb-2.5 font-mono text-[11px] uppercase tracking-wider text-gray-500">{title}</h3>
      <div className="space-y-2">{children}</div>
    </div>);

}

export function BookFilters({ filters, onToggle, onChange, onReset }: BookFiltersProps) {
  const roots = categories.filter((c) => c.parentCategoryId === null);

  return (
    <aside className="space-y-4 rounded-md border border-gray-300 bg-white p-4" aria-label="Bộ lọc sách">
      <div className="flex items-center justify-between">
        <h2 className="text-sm font-bold">Bộ lọc</h2>
        <Button variant="tertiary" size="small" onClick={onReset}>
          Xóa lọc
        </Button>
      </div>

      <Section title="Danh mục">
        {roots.map((root) =>
        <div key={root.id}>
            <Checkbox
            size="sm"
            label={root.name}
            checked={filters.categoryIds.includes(root.id)}
            onChange={() => onToggle('categoryIds', root.id)} />
          
            <div className="ml-6 mt-1.5 space-y-1.5">
              {categories.
            filter((c) => c.parentCategoryId === root.id).
            map((child) =>
            <Checkbox
              key={child.id}
              size="sm"
              label={<span className="text-gray-600">{child.name}</span>}
              checked={filters.categoryIds.includes(child.id)}
              onChange={() => onToggle('categoryIds', child.id)} />

            )}
            </div>
          </div>
        )}
        <Note>Cây danh mục Cha–Con (ParentCategoryId). Chọn mục cha = gồm cả mục con.</Note>
      </Section>

      <Section title="Khoảng giá (đ)">
        <div className="grid grid-cols-2 gap-2">
          <Input
            size="small"
            type="number"
            min={0}
            placeholder="Từ"
            aria-label="Giá từ"
            value={filters.minPrice}
            onChange={(e) => onChange({ minPrice: e.target.value })} />
          
          <Input
            size="small"
            type="number"
            min={0}
            placeholder="Đến"
            aria-label="Giá đến"
            value={filters.maxPrice}
            onChange={(e) => onChange({ maxPrice: e.target.value })} />
          
        </div>
        <p className="font-mono text-[10px] text-gray-400">Lọc theo SalePrice</p>
      </Section>

      <Section title="Đánh giá">
        <RadioGroup size="sm" spacing="tight" value={filters.minRating} onChange={(v) => onChange({ minRating: v })}>
          <Radio value="0">Tất cả</Radio>
          <Radio value="4.5">Từ 4.5★</Radio>
          <Radio value="4">Từ 4★</Radio>
          <Radio value="3">Từ 3★</Radio>
        </RadioGroup>
      </Section>

      <Section title="Tác giả">
        {authors.map((a) =>
        <Checkbox
          key={a.id}
          size="sm"
          label={a.fullName}
          checked={filters.authorIds.includes(a.id)}
          onChange={() => onToggle('authorIds', a.id)} />

        )}
      </Section>

      <Section title="Nhà xuất bản">
        {publishers.map((p) =>
        <Checkbox
          key={p.id}
          size="sm"
          label={p.name}
          checked={filters.publisherIds.includes(p.id)}
          onChange={() => onToggle('publisherIds', p.id)} />

        )}
      </Section>

      <Checkbox
        size="sm"
        label="Chỉ hiện sách còn hàng"
        checked={filters.inStockOnly}
        onChange={(e) => onChange({ inStockOnly: e.target.checked })} />
      
    </aside>);

}