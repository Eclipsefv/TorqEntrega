import { Router } from 'express';
import { insertVehicle,getVehicles,updateVehicle,getKmHistory } from '../controllers/vehicleController.js';
import { authenticateToken } from '../middlewares/authMiddleware.js';

const router = Router();

router.post('/insert', authenticateToken, insertVehicle);
router.get('/getVehicles', authenticateToken, getVehicles);
router.put('/updateVehicle/:id', authenticateToken, updateVehicle);
router.get('/kmHistory/:id', getKmHistory);

export default router;