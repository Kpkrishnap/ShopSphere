import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../../core/services/api.service';
import { AuthService } from '../../core/auth/auth.service';
import { NotificationService } from '../../core/services/notification.service';
import { AdminUser } from '../../core/models/models';
import { StatusBadgeComponent } from '../../shared/components/shared-ui.components';

const ALL_ROLES = ['Customer', 'Admin', 'SuperAdmin', 'InventoryManager', 'OrderManager', 'DeliveryManager'];

@Component({
  selector: 'app-admin-users',
  standalone: true,
  imports: [CommonModule, FormsModule, StatusBadgeComponent],
  template: `
    <div class="d-flex flex-wrap justify-content-between align-items-center gap-3 mb-4">
      <h1 class="ss-section-title">Users & Role Management</h1>
      <div class="d-flex flex-wrap gap-2">
        <input class="ss-input" style="width:200px;padding:7px 10px;" [(ngModel)]="search" (keyup.enter)="load()" placeholder="Search name/email..." />
        <select class="ss-select" style="width:165px;padding:7px 10px;" [(ngModel)]="roleFilter" (change)="load()">
          <option value="">All Roles</option>
          @for (r of availableRoles; track r) { <option [value]="r">{{ r }}</option> }
        </select>
        <button class="ss-btn ss-btn-primary ss-btn-sm" (click)="openCreate()">{{ showForm && !editingUserId ? 'Close' : '+ Add User' }}</button>
      </div>
    </div>

    @if (showForm) {
      <div class="ss-card p-4 mb-4">
        <h3 class="fs-6 fw-bold mb-3">{{ editingUserId ? 'Edit User & Roles' : 'Create New User' }}</h3>
        <div class="row g-3">
          <div class="col-md-3"><label class="ss-label">First Name</label><input class="ss-input" [(ngModel)]="form.firstName" /></div>
          <div class="col-md-3"><label class="ss-label">Last Name</label><input class="ss-input" [(ngModel)]="form.lastName" /></div>
          <div class="col-md-3"><label class="ss-label">Email</label><input class="ss-input" type="email" [(ngModel)]="form.email" [disabled]="!!editingUserId" /></div>
          <div class="col-md-3"><label class="ss-label">Phone</label><input class="ss-input" [(ngModel)]="form.phoneNumber" /></div>
          @if (!editingUserId) {
            <div class="col-md-4"><label class="ss-label">Temporary Password</label><input class="ss-input" type="password" [(ngModel)]="form.password" placeholder="Min 8 chars, e.g. User@123!" /></div>
          }
          <div class="col-12">
            <label class="ss-label">Assign Roles</label>
            <div class="d-flex flex-wrap gap-3">
              @for (r of availableRoles; track r) {
                <label class="role-check" [class.disabled]="r === 'SuperAdmin' && !isSuperAdmin">
                  <input type="checkbox"
                    [checked]="form.roles.includes(r)"
                    [disabled]="r === 'SuperAdmin' && !isSuperAdmin"
                    (change)="toggleRole(r, $event)" />
                  <span>{{ r }}</span>
                </label>
              }
            </div>
            @if (!isSuperAdmin) {
              <div class="small text-muted mt-1">Only a SuperAdmin can assign or modify the SuperAdmin role.</div>
            }
          </div>
          <div class="col-12 d-flex align-items-center gap-3">
            <label class="small d-flex align-items-center gap-2"><input type="checkbox" [(ngModel)]="form.isActive" /> Account Active</label>
            <button class="ss-btn ss-btn-primary ss-btn-sm" (click)="save()">{{ editingUserId ? 'Update User' : 'Create User' }}</button>
            <button class="ss-btn ss-btn-outline ss-btn-sm" (click)="cancel()">Cancel</button>
          </div>
        </div>
      </div>
    }

    <div class="ss-table-wrap">
      <table class="ss-table">
        <thead><tr><th>Name</th><th>Email</th><th>Roles</th><th>Status</th><th>Last Login</th><th>Actions</th></tr></thead>
        <tbody>
          @for (u of users; track u.id) {
            <tr>
              <td class="fw-semibold">{{ u.firstName }} {{ u.lastName }}</td>
              <td>{{ u.email }}</td>
              <td>
                @for (r of u.roles; track r) {
                  <app-status-badge [label]="r" variant="info" class="me-1" />
                }
              </td>
              <td><app-status-badge [label]="u.isActive ? 'Active' : 'Disabled'" [variant]="u.isActive ? 'success' : 'danger'" /></td>
              <td class="small text-muted">{{ u.lastLoginAt ? (u.lastLoginAt | date:'medium') : 'Never' }}</td>
              <td class="d-flex gap-2">
                <button class="ss-btn ss-btn-outline ss-btn-sm" (click)="openEdit(u)" [disabled]="u.roles.includes('SuperAdmin') && !isSuperAdmin">Edit</button>
                <button class="ss-btn ss-btn-danger ss-btn-sm" (click)="deleteUser(u)" [disabled]="isSelf(u) || (u.roles.includes('SuperAdmin') && !isSuperAdmin)">Delete</button>
              </td>
            </tr>
          }
        </tbody>
      </table>
    </div>
  `,
  styles: [`
    .role-check { display: inline-flex; align-items: center; gap: 6px; padding: 6px 12px; border: 1px solid var(--ss-border); border-radius: 8px; font-size: 0.84rem; font-weight: 500; cursor: pointer; background: #fff; }
    .role-check.disabled { opacity: 0.55; cursor: not-allowed; }
  `]
})
export class AdminUsersComponent implements OnInit {
  private readonly api = inject(ApiService);
  private readonly auth = inject(AuthService);
  private readonly notify = inject(NotificationService);

  users: AdminUser[] = [];
  readonly availableRoles = ALL_ROLES;
  search = '';
  roleFilter = '';
  showForm = false;
  editingUserId: string | null = null;
  form = { firstName: '', lastName: '', email: '', phoneNumber: '', password: '', roles: ['Customer'] as string[], isActive: true };

  get isSuperAdmin(): boolean {
    return this.auth.hasRole('SuperAdmin');
  }

  isSelf(u: AdminUser): boolean {
    return this.auth.currentUser()?.id === u.id;
  }

  ngOnInit(): void { this.load(); }

  load(): void {
    this.api.getUsers(this.roleFilter || undefined, this.search || undefined)
      .subscribe(res => this.users = res.data.items);
  }

  openCreate(): void {
    this.editingUserId = null;
    this.form = { firstName: '', lastName: '', email: '', phoneNumber: '', password: '', roles: ['Customer'], isActive: true };
    this.showForm = !this.showForm;
  }

  openEdit(u: AdminUser): void {
    this.editingUserId = u.id;
    this.form = {
      firstName: u.firstName,
      lastName: u.lastName,
      email: u.email,
      phoneNumber: u.phoneNumber || '',
      password: '',
      roles: [...u.roles],
      isActive: u.isActive
    };
    this.showForm = true;
  }

  toggleRole(role: string, event: Event): void {
    const checked = (event.target as HTMLInputElement).checked;
    if (checked && !this.form.roles.includes(role)) {
      this.form.roles = [...this.form.roles, role];
    } else if (!checked) {
      this.form.roles = this.form.roles.filter(r => r !== role);
    }
  }

  save(): void {
    if (this.form.roles.length === 0) {
      this.notify.warning('Select at least one role.');
      return;
    }

    if (this.editingUserId) {
      this.api.updateUserRoles(this.editingUserId, {
        roles: this.form.roles,
        isActive: this.form.isActive,
        firstName: this.form.firstName,
        lastName: this.form.lastName,
        phoneNumber: this.form.phoneNumber
      }).subscribe(() => {
        this.notify.success('User and roles updated.');
        this.cancel();
        this.load();
      });
    } else {
      this.api.createUser({
        email: this.form.email,
        password: this.form.password,
        firstName: this.form.firstName,
        lastName: this.form.lastName,
        phoneNumber: this.form.phoneNumber || undefined,
        roles: this.form.roles,
        isActive: this.form.isActive
      }).subscribe(() => {
        this.notify.success('User created successfully.');
        this.cancel();
        this.load();
      });
    }
  }

  cancel(): void {
    this.showForm = false;
    this.editingUserId = null;
  }

  deleteUser(u: AdminUser): void {
    if (!confirm(`Delete user "${u.firstName} ${u.lastName}" (${u.email})?`)) return;
    this.api.deleteUser(u.id).subscribe(() => {
      this.notify.success(`User ${u.email} deleted.`);
      this.load();
    });
  }
}
