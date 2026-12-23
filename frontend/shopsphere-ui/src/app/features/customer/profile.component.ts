import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../../core/services/api.service';
import { NotificationService } from '../../core/services/notification.service';
import { Address, CustomerProfile } from '../../core/models/models';

@Component({
  selector: 'app-profile',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="container py-4">
      <h1 class="ss-section-title mb-4">My Profile, Security & Addresses</h1>
      <div class="row g-4">
        <div class="col-lg-5 d-flex flex-column gap-4">
          @if (profile) {
            <div class="ss-card p-4">
              <h3 class="fs-6 fw-bold mb-3">Profile Details</h3>
              <div class="mb-2"><label class="ss-label">First Name</label><input class="ss-input" [(ngModel)]="profile.firstName" /></div>
              <div class="mb-2"><label class="ss-label">Last Name</label><input class="ss-input" [(ngModel)]="profile.lastName" /></div>
              <div class="mb-2"><label class="ss-label">Phone</label><input class="ss-input" [(ngModel)]="profile.phoneNumber" /></div>
              <div class="small text-muted mb-3">Email: {{ profile.email }} · Loyalty Points: <strong>{{ profile.loyaltyPoints }}</strong></div>
              <button class="ss-btn ss-btn-primary w-100" (click)="saveProfile()">Save Profile</button>
            </div>
          }

          <div class="ss-card p-4">
            <h3 class="fs-6 fw-bold mb-3">Change Password</h3>
            <div class="mb-2"><label class="ss-label">Current Password</label><input class="ss-input" type="password" [(ngModel)]="pwdForm.currentPassword" /></div>
            <div class="mb-3"><label class="ss-label">New Password</label><input class="ss-input" type="password" [(ngModel)]="pwdForm.newPassword" placeholder="Min 8 characters" /></div>
            <button class="ss-btn ss-btn-outline w-100" (click)="changePassword()">Update Password</button>
          </div>
        </div>

        <div class="col-lg-7">
          <div class="ss-card p-4 mb-4">
            <h3 class="fs-6 fw-bold mb-3">Saved Addresses</h3>
            <div class="d-flex flex-column gap-2">
              @for (a of addresses; track a.id) {
                <div class="p-3 border rounded d-flex justify-content-between align-items-start gap-2">
                  <div>
                    <strong>{{ a.label }}</strong> — {{ a.fullName }}
                    @if (a.isDefaultShipping) { <span class="badge ms-1">Default</span> }
                    <div class="small text-muted">{{ a.addressLine1 }}, {{ a.city }}, {{ a.state }} {{ a.postalCode }} · {{ a.phoneNumber }}</div>
                  </div>
                  <div class="d-flex gap-2">
                    <button class="ss-btn ss-btn-outline ss-btn-sm" (click)="editAddress(a)">Edit</button>
                    <button class="ss-btn ss-btn-danger ss-btn-sm" (click)="deleteAddress(a.id)">Delete</button>
                  </div>
                </div>
              } @empty {
                <div class="small text-muted">No addresses saved yet.</div>
              }
            </div>
          </div>

          <div class="ss-card p-4">
            <h3 class="fs-6 fw-bold mb-3">{{ editingAddressId ? 'Edit Address' : 'Add New Address' }}</h3>
            <div class="row g-2">
              <div class="col-4"><input class="ss-input" [(ngModel)]="newAddr.label" placeholder="Label (Home/Work)" /></div>
              <div class="col-4"><input class="ss-input" [(ngModel)]="newAddr.fullName" placeholder="Full Name" /></div>
              <div class="col-4"><input class="ss-input" [(ngModel)]="newAddr.phoneNumber" placeholder="Phone" /></div>
              <div class="col-12"><input class="ss-input" [(ngModel)]="newAddr.addressLine1" placeholder="Address Line 1" /></div>
              <div class="col-4"><input class="ss-input" [(ngModel)]="newAddr.city" placeholder="City" /></div>
              <div class="col-4"><input class="ss-input" [(ngModel)]="newAddr.state" placeholder="State" /></div>
              <div class="col-4"><input class="ss-input" [(ngModel)]="newAddr.postalCode" placeholder="Postal Code" /></div>
              <div class="col-12 d-flex gap-3 mt-1">
                <label class="small d-flex align-items-center gap-2"><input type="checkbox" [(ngModel)]="newAddr.isDefaultShipping" /> Default Shipping</label>
                <label class="small d-flex align-items-center gap-2"><input type="checkbox" [(ngModel)]="newAddr.isDefaultBilling" /> Default Billing</label>
              </div>
            </div>
            <div class="d-flex gap-2 mt-3">
              <button class="ss-btn ss-btn-primary" (click)="saveAddress()">{{ editingAddressId ? 'Update Address' : 'Add Address' }}</button>
              @if (editingAddressId) {
                <button class="ss-btn ss-btn-outline" (click)="resetAddressForm()">Cancel</button>
              }
            </div>
          </div>
        </div>
      </div>
    </div>
  `,
  styles: [`.badge { background: var(--ss-primary-soft); color: var(--ss-primary); padding: 2px 7px; border-radius: 999px; font-size: 0.68rem; font-weight: 700; }`]
})
export class ProfileComponent implements OnInit {
  private readonly api = inject(ApiService);
  private readonly notify = inject(NotificationService);

  profile?: CustomerProfile;
  addresses: Address[] = [];
  editingAddressId: string | null = null;
  pwdForm = { currentPassword: '', newPassword: '' };
  newAddr = this.emptyAddr();

  ngOnInit(): void {
    this.api.getProfile().subscribe(res => this.profile = res.data);
    this.loadAddresses();
  }

  loadAddresses(): void { this.api.getAddresses().subscribe(res => this.addresses = res.data); }

  saveProfile(): void {
    if (!this.profile) return;
    this.api.updateProfile(this.profile).subscribe(() => this.notify.success('Profile updated!'));
  }

  changePassword(): void {
    if (!this.pwdForm.currentPassword || !this.pwdForm.newPassword) return;
    this.api.changePassword(this.pwdForm).subscribe(() => {
      this.notify.success('Password updated successfully.');
      this.pwdForm = { currentPassword: '', newPassword: '' };
    });
  }

  editAddress(a: Address): void {
    this.editingAddressId = a.id;
    this.newAddr = {
      label: a.label, fullName: a.fullName, phoneNumber: a.phoneNumber, addressLine1: a.addressLine1,
      city: a.city, state: a.state, postalCode: a.postalCode, country: a.country,
      addressType: a.addressType, isDefaultShipping: a.isDefaultShipping, isDefaultBilling: a.isDefaultBilling
    };
  }

  saveAddress(): void {
    const req$ = this.editingAddressId
      ? this.api.updateAddress(this.editingAddressId, this.newAddr)
      : this.api.createAddress(this.newAddr);

    req$.subscribe(() => {
      this.notify.success(this.editingAddressId ? 'Address updated!' : 'Address added!');
      this.resetAddressForm();
      this.loadAddresses();
    });
  }

  deleteAddress(id: string): void {
    this.api.deleteAddress(id).subscribe(() => { this.notify.info('Address deleted.'); this.loadAddresses(); });
  }

  resetAddressForm(): void {
    this.editingAddressId = null;
    this.newAddr = this.emptyAddr();
  }

  private emptyAddr() {
    return { label: 'Home', fullName: '', phoneNumber: '', addressLine1: '', city: '', state: '', postalCode: '', country: 'India', addressType: 3, isDefaultShipping: false, isDefaultBilling: false };
  }
}
