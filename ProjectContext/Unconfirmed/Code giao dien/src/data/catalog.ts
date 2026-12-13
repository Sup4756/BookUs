import type { Author, Category, Publisher } from '../types/book';

export const categories: Category[] = [
{ id: 1, name: 'Văn học', parentCategoryId: null },
{ id: 2, name: 'Tiểu thuyết', parentCategoryId: 1 },
{ id: 3, name: 'Truyện ngắn', parentCategoryId: 1 },
{ id: 4, name: 'Kinh tế', parentCategoryId: null },
{ id: 5, name: 'Quản trị', parentCategoryId: 4 },
{ id: 6, name: 'Tài chính cá nhân', parentCategoryId: 4 },
{ id: 7, name: 'Kỹ năng sống', parentCategoryId: null },
{ id: 8, name: 'Thiếu nhi', parentCategoryId: null },
{ id: 9, name: 'Công nghệ', parentCategoryId: null }];


export const authors: Author[] = [
{ id: 1, fullName: 'Nguyễn Nhật Ánh' },
{ id: 2, fullName: 'Paulo Coelho' },
{ id: 3, fullName: 'Dale Carnegie' },
{ id: 4, fullName: 'Morgan Housel' },
{ id: 5, fullName: 'Haruki Murakami' },
{ id: 6, fullName: 'Robert C. Martin' },
{ id: 7, fullName: 'Tô Hoài' }];


export const publishers: Publisher[] = [
{ id: 1, name: 'NXB Trẻ' },
{ id: 2, name: 'NXB Hội Nhà Văn' },
{ id: 3, name: 'NXB Tổng hợp TP.HCM' },
{ id: 4, name: 'NXB Kim Đồng' },
{ id: 5, name: 'NXB Lao Động' }];