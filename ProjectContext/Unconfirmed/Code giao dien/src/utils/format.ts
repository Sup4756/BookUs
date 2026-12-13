import type { OrderStatus } from '../types/order';

export function formatVnd(value: number): string {
  return `${value.toLocaleString('vi-VN')}đ`;
}

export function discountPercent(original: number, sale: number): number {
  if (original <= 0 || sale >= original) return 0;
  return Math.round((original - sale) / original * 100);
}

export const orderStatusLabel: Record<OrderStatus, string> = {
  Pending: 'Chờ xác nhận',
  Processing: 'Đang xử lý',
  Shipping: 'Đang giao',
  Completed: 'Hoàn thành',
  Cancelled: 'Đã hủy'
};

export const orderStatusFlow: OrderStatus[] = ['Pending', 'Processing', 'Shipping', 'Completed'];

export function nextOrderStatus(status: OrderStatus): OrderStatus | null {
  const index = orderStatusFlow.indexOf(status);
  if (index === -1 || index === orderStatusFlow.length - 1) return null;
  return orderStatusFlow[index + 1];
}