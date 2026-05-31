//tokens
import { authenticateToken, authorizeRoles } from './middlewares/authMiddleware.js';

//d imports
import express from 'express';
import cors from 'cors';
import dotenv from 'dotenv';

//Router imports
import authRouter from './routes/authRouter';
import productRouter from './routes/productRouter';
import userRouter from './routes/userRouter';
import customerRouter from './routes/customerRouter';
import vehicleRouter from './routes/vehicleRouter';
import workOrderRouter from './routes/workOrderRouter';
import appointmentRouter from './routes/appointmentRouter';
import publicRoutes from './routes/publicRoutes.js'
import supplierRouter from './routes/supplierRouter';

dotenv.config();

const app = express();
const PORT = process.env.PORT || 3000;

app.use(cors());
app.use(express.json()); 

//public routes for the mobile app (OTP gmail)
app.use('/api/public', publicRoutes);

app.use('/api/auth', authRouter);

//vehicles
app.use('/api/vehicles', authenticateToken, vehicleRouter);

//products
app.use('/api/products', authenticateToken, productRouter);

//users
app.use('/api/users', authenticateToken, userRouter);

//customers
app.use('/api/customers', authenticateToken, customerRouter);

//workOrders
app.use('/api/workOrders', authenticateToken, workOrderRouter);

//Appointments
app.use('/api/appointments', authenticateToken, appointmentRouter);

//suppliers/delivery notes
app.use('/api/suppliers', authenticateToken, supplierRouter);

//health check
app.get('/', (req, res) => {
  res.send('API TorqERP: Online');
});
//server check
app.listen(PORT, () => {
  console.log(`Server running on: ${PORT}`);
});