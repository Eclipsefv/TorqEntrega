import { Router } from 'express';
import { createWorkOrder,getWorkOrders,convertToInvoice,getWorkOrderById,addLineToWorkOrder,deleteWorkOrderLine,updateWorkOrderLine,updateWorkOrder,getInvoices,updateInvoiceStatus } from '../controllers/workOrderController.js';
import { authenticateToken } from '../middlewares/authMiddleware.js';

const router = Router();

router.post('/insert', authenticateToken, createWorkOrder);
router.get('/getWorkOrders', getWorkOrders);
router.get('/getWorkOrder/:id', getWorkOrderById);
router.post('/addLine', addLineToWorkOrder)
router.put('/update/:id', updateWorkOrder);
router.put('/updateLine/:id', updateWorkOrderLine)
router.delete('/deleteLine/:id', deleteWorkOrderLine)

//invoices
router.put('/convertToInvoice/:id',convertToInvoice);
router.get('/getInvoices',getInvoices);
router.put('/updateInvoiceStatus/:id', updateInvoiceStatus);


export default router;