import React from 'react';
import { Badge } from './Badge';
import { orderStatusLabel } from '../utils/format';
import type { OrderStatus } from '../types/order';

const variantMap: Record<OrderStatus, 'primary' | 'secondary' | 'success' | 'warning' | 'error'> = {
  Pending: 'warning',
  Processing: 'primary',
  Shipping: 'secondary',
  Completed: 'success',
  Cancelled: 'error'
};

export function OrderStatusBadge({ status }: {status: OrderStatus;}) {
  return (
    <Badge variant={variantMap[status]} style="bordered" size="small">
      {orderStatusLabel[status]}
    </Badge>);

}