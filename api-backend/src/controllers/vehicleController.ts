import { Request, Response } from 'express';
import { prisma } from '../config/db.js';
 
export const insertVehicle = async (req: Request, res: Response) => {
  const { plate, brand, model, year, customerId, km } = req.body;
 
  try {
    const newVehicle = await prisma.vehicle.create({
      data: {
        plate,
        brand,
        model,
        year,
        customerId,
        km: km != null ? Number(km) : 0
      },
    });
 
    return res.status(201).json(newVehicle);
 
  } catch (error: any) {
    if (error.code === 'P2002') {
      return res.status(400).json({ message: "Plate already in use" });
    }
    if (error.code === 'P2003') {
      return res.status(400).json({ message: "Nonexistant customer" });
    }
    return res.status(500).json({ message: "Error creating vehicle", error: error.message });
  }
};
 
export const getVehicles = async (req: Request, res: Response) => {
  try {
    const vehicles = await prisma.vehicle.findMany({
      include: { customer: true },
      orderBy: { createdAt: 'desc' }
    });
    return res.status(200).json(vehicles);
  } catch (error: any) {
    return res.status(500).json({ message: "Error obtaining vehicles", error: error.message });
  }
};
 
export const updateVehicle = async (req: Request, res: Response) => {
  const { id } = req.params;
  const { plate, brand, model, year, customerId, km, kmNotes } = req.body;
 
  try {
    const current = await prisma.vehicle.findUnique({ where: { id: Number(id) } });
 
    if (!current) {
      return res.status(404).json({ message: "Vehicle not found" });
    }
 
    const operations: any[] = [
      prisma.vehicle.update({
        where: { id: Number(id) },
        data: {
          plate,
          brand,
          model,
          year,
          customerId,
          km: km != null ? Number(km) : undefined
        }
      })
    ];
 
    // Only log history if km actually changed
    if (km != null && Number(km) !== Number(current.km)) {
      operations.push(
        prisma.vehicleKmHistory.create({
          data: {
            vehicleId:  Number(id),
            km:         Number(km),
            notes:      kmNotes || null
          }
        })
      );
    }
 
    const [updatedVehicle] = await prisma.$transaction(operations);
    return res.status(200).json(updatedVehicle);
 
  } catch (error: any) {
    if (error.code === 'P2025') {
      return res.status(404).json({ message: "Vehicle not found" });
    }
    if (error.code === 'P2002') {
      return res.status(400).json({ message: "Plate already in use by another car" });
    }
    if (error.code === 'P2003') {
      return res.status(400).json({ message: "Customer ID incorrect (FK)" });
    }
    return res.status(500).json({ message: "Error on update", error: error.message });
  }
};
 
export const getKmHistory = async (req: Request, res: Response) => {
  const { id } = req.params;
 
  try {
    const history = await prisma.vehicleKmHistory.findMany({
      where:   { vehicleId: Number(id) },
      orderBy: { recordedAt: 'desc' }
    });
    return res.status(200).json(history);
  } catch (error: any) {
    return res.status(500).json({ error: 'Error fetching km history', message: error.message });
  }
};