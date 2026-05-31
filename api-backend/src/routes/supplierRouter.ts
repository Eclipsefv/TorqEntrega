import { Router } from 'express';
import {createSupplier,getSuppliers,getSupplierById,updateSupplier,createDeliveryNote,addLineToDeliveryNote,getDeliveryNotes,getDeliveryNoteById, updateDeliveryNote} from '../controllers/supplierController.js';
import {getCreditNotes,getCreditNoteById,createCreditNote,addLineToCreditNote,updateCreditNote,recalculateCreditNoteTotals} from '../controllers/creditNoteController.js';
import { authenticateToken,authorizeRoles } from '../middlewares/authMiddleware.js';
const router = Router();

router.use(authorizeRoles('MANAGER', 'ADMIN'));

router.post('/insert',         createSupplier);
router.get('/getSuppliers',    getSuppliers);
router.get('/getSupplier/:id', getSupplierById);
router.put('/update/:id',      updateSupplier);
router.post('/insertDeliveryNote',    createDeliveryNote);
router.post('/addDeliveryNoteLine',   addLineToDeliveryNote);
router.get('/getDeliveryNotes',       getDeliveryNotes);
router.get('/getDeliveryNote/:id',    getDeliveryNoteById);
router.put('/updateDeliveryNote/:id', updateDeliveryNote);

router.get('/getCreditNotes',              getCreditNotes);
router.get('/getCreditNoteById/:id',       getCreditNoteById);
router.post('/insertCreditNote',           createCreditNote);
router.post('/addCreditNoteLine',          addLineToCreditNote);
router.put('/updateCreditNote/:id',        updateCreditNote);

export default router;