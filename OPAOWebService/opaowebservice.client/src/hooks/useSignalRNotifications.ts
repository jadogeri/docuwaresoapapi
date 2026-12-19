import { useEffect, useState } from 'react';
import * as signalR from '@microsoft/signalr';
import type { RealtimeNotification } from '../types/models';

export function useSignalRNotifications(enabled: boolean) {
  const [notifications, setNotifications] = useState<RealtimeNotification[]>([]);
  const [connected, setConnected] = useState(false);

  useEffect(() => {
    if (!enabled) return;

    const connection = new signalR.HubConnectionBuilder()
      .withUrl('/hubs/notifications', {
        accessTokenFactory: () => sessionStorage.getItem('opao_bearer_token') || '',
      })
      .withAutomaticReconnect()
      .configureLogging(signalR.LogLevel.Warning)
      .build();

    connection.on('ReceiveNotification', (payload: RealtimeNotification) => {
      setNotifications((prev) => [payload, ...prev].slice(0, 30));
    });

    connection.onreconnected(() => setConnected(true));
    connection.onclose(() => setConnected(false));

    connection
      .start()
      .then(() => setConnected(true))
      .catch(() => setConnected(false));

    return () => {
      connection.stop().catch(() => {});
    };
  }, [enabled]);

  return {
    notifications,
    connected,
    clearNotifications: () => setNotifications([]),
  };
}
