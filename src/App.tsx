import React from 'react';
import { BrowserRouter as Router, Routes, Route, useLocation } from 'react-router-dom';
import './App.css';

import Layout from './components/Layout/Layout';
import ProtectedRoute from './components/Layout/ProtectedRoute';
import Login from './pages/Login/Login';
import Pesanan from './pages/Pesanan/Pesanan';
import Pelanggan from './pages/Pelanggan/Pelanggan';
import Layanan from './pages/Layanan/Layanan';
import RealtimeNotifier from './components/Layout/RealtimeNotifier';
import { getToken } from './api/client';

/* Aktif hanya setelah login; useLocation membuatnya dievaluasi ulang saat navigasi (login/logout). */
const GlobalNotifier = () => {
  useLocation();
  return getToken() ? <RealtimeNotifier /> : null;
};

function App() {
  return (
    <Router>
      <GlobalNotifier />
      <Routes>
        <Route path="/login" element={<Login />} />
        <Route 
          path="/" 
          element={
            <ProtectedRoute>
              <Layout>
                <Pesanan />
              </Layout>
            </ProtectedRoute>
          } 
        />
        <Route 
          path="/pesanan" 
          element={
            <ProtectedRoute>
              <Layout>
                <Pesanan />
              </Layout>
            </ProtectedRoute>
          } 
        />
        <Route 
          path="/pelanggan" 
          element={
            <ProtectedRoute>
              <Layout>
                <Pelanggan />
              </Layout>
            </ProtectedRoute>
          } 
        />
        <Route 
          path="/layanan" 
          element={
            <ProtectedRoute>
              <Layout>
                <Layanan />
              </Layout>
            </ProtectedRoute>
          } 
        />
      </Routes>
    </Router>
  );
}

export default App;