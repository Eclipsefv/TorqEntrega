import { Router } from 'express';
import { createCustomer,getCustomerById,getCustomers,updateCustomer } from '../controllers/customerController.js';
import { authenticateToken,authorizeRoles } from '../middlewares/authMiddleware.js';

const router = Router();

router.get('/getCustomerById/:id', authenticateToken, getCustomerById);
router.get('/getCustomers', authenticateToken, getCustomers);
router.put('/updateCustomer/:id', authenticateToken, updateCustomer)

router.use(authorizeRoles('MANAGER', 'ADMIN'));
router.post('/insertCustomer', authenticateToken, createCustomer);

export default router;