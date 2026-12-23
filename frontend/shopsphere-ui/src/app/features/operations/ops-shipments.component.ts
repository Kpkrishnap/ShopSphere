import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../../core/services/api.service';
import { NotificationService } from '../../core/services/notification.service';
import { OrderSummary, SHIPMENT_STATUS_LABELS, Shipment, Warehouse } from '../../core/models/models';
import { StatusBadgeComponent } from '../../shared/components/shared-ui.components';

@Component({
  selector: 'app-ops-shipments',
  standalone: true,
  imports: [CommonModule, FormsModule, StatusBadgeComponent],
  template: `
    <div class="d-flex justify-content-between align-items-center mb-4">
      <h1 class="ss-section-title">Shipment & Delivery Tracking</h1>
      <button class="ss-btn ss-btn-primary ss-btn-sm" (click)="showCreate = !showCreate">{{ showCreate ? 'Close' : '+ Create Shipment' }}</button>
    </div>

    @if (showCreate) {
      <div class="ss-card p-4 mb-4">
        <h3 class="fs-6 fw-bold mb-3">Dispatch New Shipment</h3>
        <div class="row g-2 align-items-end">
          <div class="col-md-3">
            <label class="ss-label">Order</label>
            <select class="ss-select" [(ngModel)]="createForm.orderId">
              @for (o of orders; track o.id) { <option [value]="o.id">{{ o.orderNumber }} ({{ o.customerName }})</option> }
            </select>
          </div>
          <div class="col-md-3">
            <label class="ss-label">Source Warehouse</label>
            <select class="ss-select" [(ngModel)]="createForm.warehouseId">
              @for (w of warehouses; track w.id) { <option [value]="w.id">{{ w.name }}</option> }
            </select>
          </div>
          <div class="col-md-2"><label class="ss-label">Carrier</label><input class="ss-input" [(ngModel)]="createForm.carrierName" /></div>
          <div class="col-md-2"><label class="ss-label">Notes</label><input class="ss-input" [(ngModel)]="createForm.notes" placeholder="Fragile / Express" /></div>
          <div class="col-md-2"><button class="ss-btn ss-btn-primary w-100" (click)="create()">Create</button></div>
        </div>
      </div>
    }

    <div class="ss-table-wrap">
      <table class="ss-table">
        <thead><tr><th>Tracking #</th><th>Order #</th><th>Warehouse</th><th>Carrier</th><th>Location Note</th><th>Status</th><th>Update</th></tr></thead>
        <tbody>
          @for (s of shipments; track s.id) {
            <tr>
              <td><code>{{ s.trackingNumber }}</code></td>
              <td class="fw-bold">{{ s.orderNumber }}</td>
              <td>{{ s.warehouseName }}</td>
              <td>{{ s.carrierName }}</td>
              <td><input class="ss-input" style="width:160px;padding:5px 8px;" [(ngModel)]="locationMap[s.id]" placeholder="e.g. Mumbai Hub" /></td>
              <td><app-status-badge [label]="label(s.status)" [variant]="s.status === 6 ? 'success' : 'info'" /></td>
              <td>
                <select class="ss-select" style="width:165px;padding:6px 8px;" [ngModel]="s.status" (ngModelChange)="updateStatus(s.id, +$event)">
                  @for (opt of statuses; track opt.value) { <option [ngValue]="opt.value">{{ opt.label }}</option> }
                </select>
              </td>
            </tr>
          }
        </tbody>
      </table>
    </div>
  `
})
export class OpsShipmentsComponent implements OnInit {
  private readonly api = inject(ApiService);
  private readonly notify = inject(NotificationService);
  shipments: Shipment[] = [];
  orders: OrderSummary[] = [];
  warehouses: Warehouse[] = [];
  statuses = Object.entries(SHIPMENT_STATUS_LABELS).map(([k, v]) => ({ value: Number(k), label: v }));
  showCreate = false;
  locationMap: Record<string, string> = {};
  createForm = { orderId: '', warehouseId: '', carrierName: 'BlueDart Express', notes: '' };

  ngOnInit(): void {
    this.load();
    this.api.getAllOrders().subscribe(res => { this.orders = res.data.items; this.createForm.orderId = res.data.items[0]?.id || ''; });
    this.api.getWarehouses().subscribe(res => { this.warehouses = res.data; this.createForm.warehouseId = res.data[0]?.id || ''; });
  }

  load(): void { this.api.getShipments().subscribe(res => this.shipments = res.data.items); }
  label(s: number): string { return SHIPMENT_STATUS_LABELS[s] || 'Unknown'; }

  create(): void {
    this.api.createShipment(this.createForm).subscribe(() => {
      this.notify.success('Shipment label created and order marked Packed.');
      this.showCreate = false;
      this.load();
    });
  }

  updateStatus(id: string, status: number): void {
    const loc = this.locationMap[id] || 'Regional Sort Hub';
    this.api.updateShipmentStatus(id, { status, location: loc, description: `Marked ${this.label(status)} at ${loc}` }).subscribe(() => {
      this.notify.success('Shipment updated & live tracking event pushed.');
      this.load();
    });
  }
}
