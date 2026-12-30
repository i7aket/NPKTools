import type { Metadata } from 'next';
import type { ReactNode } from 'react';

export const metadata: Metadata = { title: 'The calculator in React' };

export default function Layout({ children }: { children: ReactNode }) {
  return (
    <html lang="en">
      <body style={{ maxWidth: 1100, margin: '0 auto', padding: 12, fontFamily: 'system-ui' }}>{children}</body>
    </html>
  );
}
