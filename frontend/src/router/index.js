import { createRouter, createWebHistory } from 'vue-router'
import Dashboard from '../views/Dashboard.vue'
import Clients from '../views/Clients.vue'
import Transactions from '../views/Transactions.vue'
import Arbitrage from '../views/Arbitrage.vue'

const routes = [
  {
    path: '/',
    name: 'Dashboard',
    component: Dashboard
  },
  {
    path: '/clients',
    name: 'Clients',
    component: Clients
  },
  {
    path: '/transactions',
    name: 'Transactions',
    component: Transactions
  },
  {
    path: '/arbitrage',
    name: 'Arbitrage',
    component: Arbitrage
  }
]

const router = createRouter({
  history: createWebHistory(),
  routes
})

export default router
