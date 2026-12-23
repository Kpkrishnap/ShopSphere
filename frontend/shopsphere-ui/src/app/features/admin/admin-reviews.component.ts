import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ApiService } from '../../core/services/api.service';
import { NotificationService } from '../../core/services/notification.service';
import { Review } from '../../core/models/models';
import { RatingStarsComponent, StatusBadgeComponent } from '../../shared/components/shared-ui.components';

@Component({
  selector: 'app-admin-reviews',
  standalone: true,
  imports: [CommonModule, RatingStarsComponent, StatusBadgeComponent],
  template: `
    <h1 class="ss-section-title mb-4">Review Moderation</h1>
    <div class="ss-table-wrap">
      <table class="ss-table">
        <thead><tr><th>Product</th><th>Author</th><th>Rating</th><th>Title / Comment</th><th>Status</th><th>Actions</th></tr></thead>
        <tbody>
          @for (r of reviews; track r.id) {
            <tr>
              <td class="fw-semibold">{{ r.productName }}</td>
              <td>{{ r.authorName }}</td>
              <td><app-rating-stars [rating]="r.rating" /></td>
              <td><strong>{{ r.title }}</strong><div class="small text-muted">{{ r.comment }}</div></td>
              <td><app-status-badge [label]="r.status === 2 ? 'Approved' : r.status === 3 ? 'Rejected' : 'Pending'" [variant]="r.status === 2 ? 'success' : r.status === 3 ? 'danger' : 'warning'" /></td>
              <td class="d-flex gap-2">
                <button class="ss-btn ss-btn-outline ss-btn-sm" (click)="moderate(r.id, 2)">Approve</button>
                <button class="ss-btn ss-btn-danger ss-btn-sm" (click)="moderate(r.id, 3)">Reject</button>
              </td>
            </tr>
          }
        </tbody>
      </table>
    </div>
  `
})
export class AdminReviewsComponent implements OnInit {
  private readonly api = inject(ApiService);
  private readonly notify = inject(NotificationService);
  reviews: Review[] = [];

  ngOnInit(): void { this.load(); }
  load(): void { this.api.getModerationReviews().subscribe(res => this.reviews = res.data.items); }
  moderate(id: string, status: number): void {
    this.api.moderateReview(id, status).subscribe(() => { this.notify.success('Review status updated.'); this.load(); });
  }
}

