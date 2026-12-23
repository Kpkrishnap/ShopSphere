import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../../core/services/api.service';
import { NotificationService } from '../../core/services/notification.service';
import { InventoryItem, ProductListItem, StockTransaction, Warehouse } from '../../core/models/models';
import { StatusBadgeComponent } from '../../shared/components/shared-ui.components';

@Component({
  selector: 'app-ops-inventory',
  standalone: true,
  imports: [CommonModule, FormsModule, StatusBadgeComponent],
  template: `
    <div class="d-flex flex-wrap justify-content-between align-items-center gap-3 mb-4">
      <h1 class="ss-section-title">Stock Management & Allocation</h1>
      <div class="d-flex flex-wrap gap-2 align-items-center">
        <label class="d-flex align-items-center gap-2 small fw-semibold">
          <input type="checkbox" [(ngModel)]="lowStockOnly" (change)="load()" /> Low stock only
        </label>
        <button class="ss-btn ss-btn-primary ss-btn-sm" (click)="showAllocate = !showAllocate">+ Allocate Stock</button>
        <button class="ss-btn ss-btn-outline ss-btn-sm" (click)="showHistory = !showHistory">{{ showHistory ? 'Show Inventory' : 'Transaction History' }}</button>
      </div>
    </div>

    @if (showAllocate) {
      <div class="ss-card p-4 mb-4">
        <h3 class="fs-6 fw-bold mb-3">Allocate Stock to Warehouse</h3>
        <div class="row g-2 align-items-end">
          <div class="col-md-3">
            <label class="ss-label">Warehouse</label>
            <select class="ss-select" [(ngModel)]="allocForm.warehouseId">
              @for (w of warehouses; track w.id) { <option [value]="w.id">{{ w.name }}</option> }
            </select>
          </div>
          <div class="col-md-4">
            <label class="ss-label">Product</label>
            <select class="ss-select" [(ngModel)]="allocForm.productId">
              @for (p of products; track p.id) { <option [value]="p.id">{{ p.name }} ({{ p.sku }})</option> }
            </select>
          </div>
          <div class="col-md-1"><label class="ss-label">Qty</label><input class="ss-input" type="number" [(ngModel)]="allocForm.quantity" /></div>
          <div class="col-md-2"><label class="ss-label">Bin / Reorder</label><input class="ss-input" [(ngModel)]="allocForm.binLocation" placeholder="A-01-2" /></div>
          <div class="col-md-2"><button class="ss-btn ss-btn-primary w-100" (click)="allocate()">Allocate</button></div>
        </div>
      </div>
    }

    @if (adjustTarget) {
      <div class="ss-card p-4 mb-4" style="border-color: var(--ss-primary);">
        <h3 class="fs-6 fw-bold mb-3">Record Stock Movement — {{ adjustTarget.sku }} ({{ adjustTarget.warehouseName }})</h3>
        <div class="row g-2 align-items-end">
          <div class="col-md-3">
            <label class="ss-label">Movement Type</label>
            <select class="ss-select" [(ngModel)]="adjustForm.transactionType">
              <option [ngValue]="1">Inbound (Receive)</option>
              <option [ngValue]="2">Outbound (Dispatch)</option>
              <option [ngValue]="5">Adjustment (Audit)</option>
              <option [ngValue]="6">Transfer In</option>
              <option [ngValue]="7">Transfer Out</option>
              <option [ngValue]="8">Return Restock</option>
              <option [ngValue]="9">Damaged / Write-off</option>
            </select>
          </div>
          <div class="col-md-2"><label class="ss-label">Qty Change (+/-)</label><input class="ss-input" type="number" [(ngModel)]="adjustForm.quantityChange" /></div>
          <div class="col-md-4"><label class="ss-label">Reason / Notes</label><input class="ss-input" [(ngModel)]="adjustForm.notes" placeholder="e.g. PO-442 received" /></div>
          <div class="col-md-3 d-flex gap-2">
            <button class="ss-btn ss-btn-primary flex-grow-1" (click)="submitAdjust()">Apply</button>
            <button class="ss-btn ss-btn-outline" (click)="adjustTarget = null">Cancel</button>
          </div>
        </div>
      </div>
    }

    @if (!showHistory) {
      <div class="ss-table-wrap">
        <table class="ss-table">
          <thead><tr><th>SKU</th><th>Product</th><th>Warehouse</th><th>On Hand</th><th>Reserved</th><th>Available</th><th>Status</th><th>Actions</th></tr></thead>
          <tbody>
            @for (item of items; track item.id) {
              <tr>
                <td><code>{{ item.sku }}</code></td>
                <td class="fw-semibold">{{ item.productName }} @if (item.variantName) { <span class="text-muted small">({{ item.variantName }})</span> }</td>
                <td>{{ item.warehouseName }}</td>
                <td>{{ item.quantityOnHand }}</td>
                <td>{{ item.quantityReserved }}</td>
                <td class="fw-bold">{{ item.quantityAvailable }}</td>
                <td><app-status-badge [label]="item.isLowStock ? 'Low Stock' : 'Healthy'" [variant]="item.isLowStock ? 'danger' : 'success'" /></td>
                <td class="d-flex gap-1">
                  <button class="ss-btn ss-btn-outline ss-btn-sm" (click)="quickAdjust(item.id, 10)">+10</button>
                  <button class="ss-btn ss-btn-outline ss-btn-sm" (click)="quickAdjust(item.id, -1)">-1</button>
                  <button class="ss-btn ss-btn-outline ss-btn-sm" (click)="openAdjust(item)">Move</button>
                </td>
              </tr>
            }
          </tbody>
        </table>
      </div>
    } @else {
      <div class="ss-table-wrap">
        <table class="ss-table">
          <thead><tr><th>Date</th><th>SKU</th><th>Warehouse</th><th>Type</th><th>Change</th><th>Before → After</th><th>Reference</th><th>Notes</th></tr></thead>
          <tbody>
            @for (t of transactions; track t.id) {
              <tr>
                <td class="small">{{ t.createdAt | date:'short' }}</td>
                <td><code>{{ t.sku }}</code></td>
                <td>{{ t.warehouseName }}</td>
                <td><app-status-badge [label]="txLabel(t.transactionType)" variant="info" /></td>
                <td [class.text-success]="t.quantityChange > 0" [class.text-danger]="t.quantityChange < 0" class="fw-bold">{{ t.quantityChange > 0 ? '+' : '' }}{{ t.quantityChange }}</td>
                <td>{{ t.quantityBefore }} → {{ t.quantityAfter }}</td>
                <td class="small">{{ t.referenceType }}</td>
                <td class="small text-muted">{{ t.notes }}</td>
              </tr>
            }
          </tbody>
        </table>
      </div>
    }
  `
})
export class OpsInventoryComponent implements OnInit {
  private readonly api = inject(ApiService);
  private readonly notify = inject(NotificationService);
  items: InventoryItem[] = [];
  transactions: StockTransaction[] = [];
  warehouses: Warehouse[] = [];
  products: ProductListItem[] = [];
  lowStockOnly = false;
  showHistory = false;
  showAllocate = false;
  adjustTarget: InventoryItem | null = null;
  allocForm = { warehouseId: '', productId: '', quantity: 25, reorderLevel: 10, binLocation: 'A-01-1' };
  adjustForm = { transactionType: 1, quantityChange: 10, notes: '' };

  ngOnInit(): void {
    this.load();
    this.api.getWarehouses().subscribe(res => { this.warehouses = res.data; this.allocForm.warehouseId = res.data[0]?.id || ''; });
    this.api.getProducts({ pageSize: 100 }).subscribe(res => { this.products = res.data.items; this.allocForm.productId = res.data.items[0]?.id || ''; });
  }

  load(): void {
    this.api.getInventory(this.lowStockOnly).subscribe(res => this.items = res.data.items);
    this.api.getStockTransactions().subscribe(res => this.transactions = res.data.items);
  }

  quickAdjust(inventoryId: string, delta: number): void {
    this.api.adjustInventory({ inventoryId, transactionType: 5, quantityChange: delta, notes: 'Quick adjustment via Manager Portal' }).subscribe(() => {
      this.notify.success(`Stock adjusted by ${delta > 0 ? '+' : ''}${delta}.`);
      this.load();
    });
  }

  openAdjust(item: InventoryItem): void {
    this.adjustTarget = item;
    this.adjustForm = { transactionType: 1, quantityChange: 10, notes: '' };
  }

  submitAdjust(): void {
    if (!this.adjustTarget) return;
    this.api.adjustInventory({ inventoryId: this.adjustTarget.id, ...this.adjustForm }).subscribe(() => {
      this.notify.success('Stock movement recorded.');
      this.adjustTarget = null;
      this.load();
    });
  }

  allocate(): void {
    this.api.allocateInventory(this.allocForm).subscribe(() => {
      this.notify.success('Stock allocated to warehouse.');
      this.showAllocate = false;
      this.load();
    });
  }

  txLabel(t: number): string {
    return ({ 1: 'Inbound', 2: 'Outbound', 3: 'Reserve', 4: 'Release', 5: 'Adjustment', 6: 'Transfer In', 7: 'Transfer Out', 8: 'Return Restock', 9: 'Damaged' } as Record<number, string>)[t] || 'Move';
  }
}
