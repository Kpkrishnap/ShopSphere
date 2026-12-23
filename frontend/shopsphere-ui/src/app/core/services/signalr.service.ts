import { Injectable, inject } from '@angular/core';
import * as signalR from '@microsoft/signalr';
import { environment } from '../../../environments/environment';
import { AuthService } from '../auth/auth.service';
import { NotificationService } from './notification.service';

@Injectable({ providedIn: 'root' })
export class SignalRService {
  private readonly auth = inject(AuthService);
  private readonly notify = inject(NotificationService);
  private orderConnection?: signalR.HubConnection;
  private inventoryConnection?: signalR.HubConnection;

  async connectOrderUpdates(onUpdate: (payload: { orderId: string; orderNumber: string; status: string }) => void): Promise<void> {
    if (!this.auth.accessToken) return;
    if (this.orderConnection?.state === signalR.HubConnectionState.Connected) return;

    this.orderConnection = new signalR.HubConnectionBuilder()
      .withUrl(`${environment.hubUrl}/orders`, {
        accessTokenFactory: () => this.auth.accessToken ?? ''
      })
      .withAutomaticReconnect()
      .build();

    this.orderConnection.on('OrderStatusUpdated', payload => {
      this.notify.info(`Order ${payload.orderNumber} is now ${payload.status}`);
      onUpdate(payload);
    });

    try {
      await this.orderConnection.start();
    } catch {
      // Graceful fallback
    }
  }

  async connectInventoryAlerts(onAlert: (payload: { sku: string; quantityAvailable: number; reorderLevel: number }) => void): Promise<void> {
    if (!this.auth.accessToken) return;
    if (this.inventoryConnection?.state === signalR.HubConnectionState.Connected) return;

    this.inventoryConnection = new signalR.HubConnectionBuilder()
      .withUrl(`${environment.hubUrl}/inventory`, {
        accessTokenFactory: () => this.auth.accessToken ?? ''
      })
      .withAutomaticReconnect()
      .build();

    this.inventoryConnection.on('LowStockAlert', payload => {
      this.notify.warning(`Low stock alert: ${payload.sku} has only ${payload.quantityAvailable} left (reorder ≤ ${payload.reorderLevel}).`);
      onAlert(payload);
    });

    try {
      await this.inventoryConnection.start();
    } catch {
      // Graceful fallback
    }
  }

  disconnect(): void {
    this.orderConnection?.stop();
    this.inventoryConnection?.stop();
  }
}
