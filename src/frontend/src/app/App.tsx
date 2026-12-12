import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { useState } from 'react';
import { BrowserRouter, Route, Routes } from 'react-router';
import { ScorecardPage } from '../scorecard/ScorecardPage';

export function App() {
  const [queryClient] = useState(() => new QueryClient());
  return (
    <QueryClientProvider client={queryClient}>
      <BrowserRouter>
        <Routes>
          <Route path="*" element={<ScorecardPage />} />
        </Routes>
      </BrowserRouter>
    </QueryClientProvider>
  );
}
