// firebase-messaging-sw.js — service worker for receiving FCM messages on web
// when the app is in the background.
//
// IMPORTANT: This file MUST be served from the site root at this exact name.
// Firebase Messaging looks for it automatically. If you change the project's
// firebaseConfig, also update this file.

importScripts('https://www.gstatic.com/firebasejs/10.13.2/firebase-app-compat.js');
importScripts('https://www.gstatic.com/firebasejs/10.13.2/firebase-messaging-compat.js');

firebase.initializeApp({
  apiKey: 'AIzaSyB7CFkC9IQPmFtPipT2q-vx178mBM_aep8',
  authDomain: 'ai-assistant-ed44f.firebaseapp.com',
  projectId: 'ai-assistant-ed44f',
  storageBucket: 'ai-assistant-ed44f.firebasestorage.app',
  messagingSenderId: '656813489740',
  appId: '1:656813489740:web:b39a9969382bcb3ffa3ee9',
});

const messaging = firebase.messaging();

messaging.onBackgroundMessage((payload) => {
  const title = (payload.notification && payload.notification.title) || 'AI Assistant';
  const body = (payload.notification && payload.notification.body) || '';
  self.registration.showNotification(title, {
    body,
    icon: '/icons/Icon-192.png',
    badge: '/icons/Icon-192.png',
    data: payload.data || {},
  });
});

self.addEventListener('notificationclick', (event) => {
  event.notification.close();
  event.waitUntil(
    clients.matchAll({ type: 'window', includeUncontrolled: true }).then((list) => {
      for (const c of list) {
        if ('focus' in c) return c.focus();
      }
      if (clients.openWindow) return clients.openWindow('/');
    })
  );
});
