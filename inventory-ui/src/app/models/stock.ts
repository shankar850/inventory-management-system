export interface StockAdjustment {
    quantityChange: number;
    reason: string;
  }
  
  export interface StockMovement {
    id: number;
    quantityChange: number;
    stockAfter: number;
    reason: string;
    performedBy: string;
    createdAt: string;
  }