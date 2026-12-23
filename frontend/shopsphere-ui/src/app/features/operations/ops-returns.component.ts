import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../../core/services/api.service';
import { NotificationService } from '../../core/services/notification.service';
import { RETURN_STATUS_LABELS, ReturnDto } from '../../core/models/models';
import { StatusBadgeComponent } from '../../shared/components/shared-ui.components';

@Component({
  selector: 'app-ops-returns',
  standalone: true,
  imports: [CommonModule, FormsModule, StatusBadgeComponent],
  template: `
    <h1 class="ss-section-title mb-4">Return & Refund Processing</h1>
    <div class="ss-table-wrap">
      <table class="ss-table">
        <thead><tr><th>Return #</th><th>Order #</th><th>Customer</th><th>Reason</th><th>Refund</th><th>Status</th><th>Notes</th><th>Actions</th></tr></thead>
        <tbody>
          @for (r of returns; track r.id) {
            <tr>
              <td class="fw-bold">{{ r.returnNumber }}</td>
              <td>{{ r.orderNumber }}</td>
              <td>{{ r.customerName }}</td>
              <td class="small">{{ r.reason }}</td>
              <td>₹{{ r.requestedRefundAmount | number:'1.2-2' }}</td>
              <td><app-status-badge [label]="label(r.status)" [variant]="r.status === 8 ? 'success' : r.status === 3 ? 'danger' : 'warning'" /></td>
              <td><input class="ss-input" style="width:150px;padding:5px 8px;" [(ngModel)]="notesMap[r.id]" placeholder="Inspection notes" /></td>
              <td class="d-flex gap-1">
                <button class="ss-btn ss-btn-outline ss-btn-sm" (click)="process(r.id, 2, true)">Approve</button>
                <button class="ss-btn ss-btn-primary ss-btn-sm" (click)="process(r.id, 8, false)">Refund</button>
                <button class="ss-btn ss-btn-danger ss-btn-sm" (click)="process(r.id, 3, false)">Reject</button>
              </td>
            </tr>
          } @empty {
            <tr><td colspan="8" class="text-center text-muted py-4">No return requests in queue.</td></tr>
          }
        </tbody>
      </table>
    </div>
  `
})
export class OpsReturnsComponent implements OnInit {
  private readonly api = inject(ApiService);
  private readonly notify = inject(NotificationService);
  returns: ReturnDto[] = [];
  notesMap: Record<string, string> = {};

  ngOnInit(): void { this.load(); }
  load(): void { this.api.getAllReturns().subscribe(res => this.returns = res.data.items); }
  label(s: number): string { return RETURN_STATUS_LABELS[s] || 'Unknown'; }
  process(id: string, status: number, restockItems: boolean): void {
    this.api.processReturn(id, { status, restockItems, adminNotes: this.notesMap[id] || 'Processed in Manager Portal' }).subscribe(() => {
      this.notify.success(`Return marked ${this.label(status)}.`);
      this.load();
    });
  }
}
